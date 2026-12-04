using AutoTJ.Entities;

namespace AutoTJ.Repositories;

public interface IMessageRepository
{
    Task<IReadOnlyCollection<Message>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Message>> GetConversationAsync(
        Guid userId,
        Guid otherUserId,
        Guid carId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Message>> GetUndeliveredForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Message>> GetUnreadInConversationAsync(
        Guid userId,
        Guid otherUserId,
        Guid carId,
        CancellationToken cancellationToken);

    Task AddAsync(Message message, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
