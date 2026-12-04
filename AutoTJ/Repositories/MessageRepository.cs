using AutoTJ.Data;
using AutoTJ.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly ApplicationDbContext _dbContext;

    public MessageRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Message>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Messages
            .AsNoTracking()
            .Include(message => message.Attachments)
            .Include(message => message.Car).ThenInclude(car => car.Images)
            .Where(message => message.SenderId == userId || message.ReceiverId == userId)
            .OrderBy(message => message.SentAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Message>> GetConversationAsync(
        Guid userId,
        Guid otherUserId,
        Guid carId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Messages
            .AsNoTracking()
            .Include(message => message.Attachments)
            .Where(message => message.CarId == carId
                && ((message.SenderId == userId && message.ReceiverId == otherUserId)
                    || (message.SenderId == otherUserId && message.ReceiverId == userId)))
            .OrderBy(message => message.SentAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Message>> GetUndeliveredForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Messages
            .Where(message => message.ReceiverId == userId && message.Status == MessageStatus.Sent)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Message>> GetUnreadInConversationAsync(
        Guid userId,
        Guid otherUserId,
        Guid carId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Messages
            .Where(message => message.CarId == carId
                && message.SenderId == otherUserId
                && message.ReceiverId == userId
                && message.Status != MessageStatus.Read)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Message message, CancellationToken cancellationToken)
    {
        await _dbContext.Messages.AddAsync(message, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
