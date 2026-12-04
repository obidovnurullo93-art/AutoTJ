using AutoTJ.Entities;

namespace AutoTJ.Repositories;

public interface IContactMessageRepository
{
    Task<IReadOnlyCollection<ContactMessage>> GetAllAsync(CancellationToken cancellationToken);

    Task<ContactMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(ContactMessage message, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
