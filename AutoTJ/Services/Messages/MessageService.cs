using AutoTJ.DTOs.Messages;
using AutoTJ.Entities;
using AutoTJ.Hubs;
using AutoTJ.Repositories;
using AutoTJ.Services.Uploads;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Services.Messages;

public class MessageService : IMessageService
{
    private readonly IMessageRepository _messageRepository;
    private readonly ICarRepository _carRepository;
    private readonly UserManager<User> _userManager;
    private readonly IHubContext<ChatHub> _hubContext;

    public MessageService(
        IMessageRepository messageRepository,
        ICarRepository carRepository,
        UserManager<User> userManager,
        IHubContext<ChatHub> hubContext)
    {
        _messageRepository = messageRepository;
        _carRepository = carRepository;
        _userManager = userManager;
        _hubContext = hubContext;
    }

    public async Task<IReadOnlyCollection<ConversationSummaryDto>> GetConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        // Открывая список диалогов, пользователь фактически "онлайн" прямо сейчас —
        // помечаем ожидавшие его сообщения доставленными (и для curl/REST-тестов без
        // живого SignalR-соединения этот путь остаётся единственным триггером).
        await MarkDeliveredForUserAsync(userId, cancellationToken);

        var messages = await _messageRepository.GetAllForUserAsync(userId, cancellationToken);
        if (messages.Count == 0)
        {
            return [];
        }

        var groups = messages
            .GroupBy(message => (message.CarId, OtherUserId: message.SenderId == userId ? message.ReceiverId : message.SenderId))
            .ToArray();

        // Один запрос на всех собеседников сразу, вместо FindByIdAsync в цикле по
        // каждому диалогу (N+1 запросов к базе при большом количестве переписок).
        var otherUserIds = groups.Select(group => group.Key.OtherUserId).Distinct().ToArray();
        var otherUsers = await _userManager.Users
            .Where(user => otherUserIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, cancellationToken);

        return groups
            .Select(group =>
            {
                var last = group.OrderByDescending(message => message.SentAt).First();
                var car = last.Car;
                var unreadCount = group.Count(message => message.ReceiverId == userId && message.Status != MessageStatus.Read);
                otherUsers.TryGetValue(group.Key.OtherUserId, out var otherUser);

                return new ConversationSummaryDto
                {
                    CarId = group.Key.CarId,
                    CarTitle = car is null ? "Автомобиль" : $"{car.Brand} {car.Model}".Trim(),
                    CarPhotoUrl = car?.Images
                        .OrderByDescending(image => image.IsMain)
                        .Select(image => image.ImageUrl)
                        .FirstOrDefault(),
                    OtherUserId = group.Key.OtherUserId,
                    OtherUserName = otherUser is null
                        ? "Пользователь AutoTJ"
                        : $"{otherUser.FirstName} {otherUser.LastName}".Trim(),
                    OtherUserAvatarUrl = otherUser?.AvatarUrl,
                    LastMessage = ToResponse(last),
                    UnreadCount = unreadCount
                };
            })
            .OrderByDescending(summary => summary.LastMessage!.SentAt)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<MessageResponseDto>> GetConversationMessagesAsync(
        Guid userId,
        Guid otherUserId,
        Guid carId,
        CancellationToken cancellationToken)
    {
        var unread = await _messageRepository.GetUnreadInConversationAsync(userId, otherUserId, carId, cancellationToken);
        if (unread.Count > 0)
        {
            foreach (var message in unread)
            {
                message.Status = MessageStatus.Read;
            }

            await _messageRepository.SaveChangesAsync(cancellationToken);

            await _hubContext.Clients.Group(otherUserId.ToString()).SendAsync(
                "MessagesRead",
                new { carId, readByUserId = userId, messageIds = unread.Select(message => message.Id).ToArray() },
                cancellationToken);
        }

        var messages = await _messageRepository.GetConversationAsync(userId, otherUserId, carId, cancellationToken);
        return messages.Select(ToResponse).ToArray();
    }

    public async Task<MessageMutationResult> SendMessageAsync(
        Guid senderId,
        SendMessageDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.ReceiverId == senderId)
        {
            return MessageMutationResult.Invalid("Нельзя отправить сообщение самому себе.");
        }

        var receiver = await _userManager.FindByIdAsync(dto.ReceiverId.ToString());
        if (receiver is null)
        {
            return MessageMutationResult.ReceiverNotFound();
        }

        var car = await _carRepository.GetByIdAsync(dto.CarId, cancellationToken);
        if (car is null)
        {
            return MessageMutationResult.CarNotFound();
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            SenderId = senderId,
            ReceiverId = dto.ReceiverId,
            CarId = dto.CarId,
            Type = dto.Type,
            SentAt = DateTime.UtcNow,
            Status = MessageStatus.Sent
        };

        switch (dto.Type)
        {
            case MessageType.Text:
                var text = dto.Text?.Trim();
                if (string.IsNullOrWhiteSpace(text))
                {
                    return MessageMutationResult.Invalid("Введите текст сообщения.");
                }

                message.Text = text;
                break;

            case MessageType.Image:
                var imageUrls = dto.AttachmentUrls.Where(url => !string.IsNullOrWhiteSpace(url)).ToArray();
                if (imageUrls.Length == 0)
                {
                    return MessageMutationResult.Invalid("Прикрепите хотя бы одну фотографию.");
                }

                // Ссылки на вложения должны указывать только на файлы, реально сохранённые
                // через /api/messages/attachments (по формату URL, см. UploadedFileStorage) —
                // иначе клиент мог бы подсунуть произвольный путь, который позже кто-то
                // попробует удалить/прочитать как вложение сообщения.
                if (imageUrls.Any(url => !UploadedFileStorage.IsValidUploadUrl(
                        url, UploadedFileStorage.MessageImagesUrlPrefix, UploadedFileStorage.ImageExtensionsByContentType.Values.ToArray())))
                {
                    return MessageMutationResult.Invalid("Недопустимая ссылка на вложение.");
                }

                // Фото можно отправить вместе с подписью (одновременная отправка текста
                // и фотографии одним сообщением) — текст необязателен.
                message.Text = dto.Text?.Trim() ?? string.Empty;

                foreach (var url in imageUrls)
                {
                    message.Attachments.Add(new MessageAttachment { Url = url.Trim() });
                }

                break;

            case MessageType.Voice:
                var voiceUrl = dto.AttachmentUrls.FirstOrDefault(url => !string.IsNullOrWhiteSpace(url));
                if (voiceUrl is null)
                {
                    return MessageMutationResult.Invalid("Голосовое сообщение не загружено.");
                }

                if (!UploadedFileStorage.IsValidUploadUrl(
                        voiceUrl, UploadedFileStorage.MessageVoiceUrlPrefix, UploadedFileStorage.AudioExtensionsByContentType.Values.ToArray()))
                {
                    return MessageMutationResult.Invalid("Недопустимая ссылка на вложение.");
                }

                message.Attachments.Add(new MessageAttachment { Url = voiceUrl.Trim() });
                break;
        }

        await _messageRepository.AddAsync(message, cancellationToken);
        await _messageRepository.SaveChangesAsync(cancellationToken);

        var response = ToResponse(message);

        // Отправляем сообщение в реальном времени получателю и "эхом" — остальным
        // вкладкам/устройствам отправителя, чтобы его UI тоже обновился без перезагрузки.
        await _hubContext.Clients.Group(dto.ReceiverId.ToString()).SendAsync("ReceiveMessage", response, cancellationToken);
        await _hubContext.Clients.Group(senderId.ToString()).SendAsync("MessageSent", response, cancellationToken);

        return MessageMutationResult.Success(response);
    }

    public async Task MarkDeliveredForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var undelivered = await _messageRepository.GetUndeliveredForUserAsync(userId, cancellationToken);
        if (undelivered.Count == 0)
        {
            return;
        }

        foreach (var message in undelivered)
        {
            message.Status = MessageStatus.Delivered;
        }

        await _messageRepository.SaveChangesAsync(cancellationToken);

        foreach (var group in undelivered.GroupBy(message => new { message.SenderId, message.CarId }))
        {
            await _hubContext.Clients.Group(group.Key.SenderId.ToString()).SendAsync(
                "MessagesDelivered",
                new { carId = group.Key.CarId, deliveredToUserId = userId, messageIds = group.Select(message => message.Id).ToArray() },
                cancellationToken);
        }
    }

    private static MessageResponseDto ToResponse(Message message)
    {
        return new MessageResponseDto
        {
            Id = message.Id,
            SenderId = message.SenderId,
            ReceiverId = message.ReceiverId,
            CarId = message.CarId,
            Type = message.Type,
            Text = message.Text,
            AttachmentUrls = message.Attachments.Select(attachment => attachment.Url).ToArray(),
            SentAt = message.SentAt,
            Status = message.Status
        };
    }
}
