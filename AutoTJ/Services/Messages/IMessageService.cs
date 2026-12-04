using AutoTJ.DTOs.Messages;

namespace AutoTJ.Services.Messages;

public interface IMessageService
{
    Task<IReadOnlyCollection<ConversationSummaryDto>> GetConversationsAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MessageResponseDto>> GetConversationMessagesAsync(
        Guid userId,
        Guid otherUserId,
        Guid carId,
        CancellationToken cancellationToken);

    Task<MessageMutationResult> SendMessageAsync(Guid senderId, SendMessageDto dto, CancellationToken cancellationToken);

    Task MarkDeliveredForUserAsync(Guid userId, CancellationToken cancellationToken);
}
