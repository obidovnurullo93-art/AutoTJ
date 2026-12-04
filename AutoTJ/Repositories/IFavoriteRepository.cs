using AutoTJ.Entities;

namespace AutoTJ.Repositories;

public interface IFavoriteRepository
{
    Task<IReadOnlyCollection<Favorite>> GetByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Guid>> GetCarIdsByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<Favorite?> GetAsync(Guid userId, Guid carId, CancellationToken cancellationToken);

    Task<Favorite?> GetWithCarAsync(Guid userId, Guid carId, CancellationToken cancellationToken);

    Task AddAsync(Favorite favorite, CancellationToken cancellationToken);

    void Remove(Favorite favorite);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
