using AutoTJ.Data;
using AutoTJ.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Repositories;

public class ContactMessageRepository : IContactMessageRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ContactMessageRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<ContactMessage>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.ContactMessages
            .AsNoTracking()
            .OrderByDescending(message => message.SentAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ContactMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.ContactMessages
            .FirstOrDefaultAsync(message => message.Id == id, cancellationToken);
    }

    public async Task AddAsync(ContactMessage message, CancellationToken cancellationToken)
    {
        await _dbContext.ContactMessages.AddAsync(message, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
