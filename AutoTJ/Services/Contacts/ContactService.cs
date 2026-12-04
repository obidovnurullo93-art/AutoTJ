using AutoTJ.DTOs.Contacts;
using AutoTJ.Entities;
using AutoTJ.Repositories;

namespace AutoTJ.Services.Contacts;

public class ContactService : IContactService
{
    private readonly IContactMessageRepository _contactMessageRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<ContactService> _logger;

    public ContactService(
        IContactMessageRepository contactMessageRepository,
        IEmailService emailService,
        ILogger<ContactService> logger)
    {
        _contactMessageRepository = contactMessageRepository;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<ContactMessageResponseDto> CreateAsync(CreateContactMessageDto dto, CancellationToken cancellationToken)
    {
        var message = new ContactMessage
        {
            Id = Guid.NewGuid(),
            Name = dto.Name.Trim(),
            Email = dto.Email.Trim(),
            Subject = dto.Subject.Trim(),
            Text = dto.Text.Trim(),
            SentAt = DateTime.UtcNow,
            Status = ContactMessageStatus.New
        };

        await _contactMessageRepository.AddAsync(message, cancellationToken);
        await _contactMessageRepository.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailService.SendContactNotificationAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Обращение уже сохранено в БД — сбой почты не должен приводить к его потере
            // или к ошибке у отправителя, только к записи в лог для последующей проверки.
            _logger.LogWarning(ex, "Не удалось отправить email-уведомление по обращению {ContactMessageId}.", message.Id);
        }

        return ToResponse(message);
    }

    public async Task<IReadOnlyCollection<ContactMessageResponseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var messages = await _contactMessageRepository.GetAllAsync(cancellationToken);
        return messages.Select(ToResponse).ToArray();
    }

    public async Task<bool> MarkAsReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var message = await _contactMessageRepository.GetByIdAsync(id, cancellationToken);
        if (message is null)
        {
            return false;
        }

        message.Status = ContactMessageStatus.Read;
        await _contactMessageRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ContactMessageResponseDto ToResponse(ContactMessage message)
    {
        return new ContactMessageResponseDto
        {
            Id = message.Id,
            Name = message.Name,
            Email = message.Email,
            Subject = message.Subject,
            Text = message.Text,
            SentAt = message.SentAt,
            Status = message.Status
        };
    }
}
