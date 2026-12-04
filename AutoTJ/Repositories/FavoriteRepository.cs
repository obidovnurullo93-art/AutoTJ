using AutoTJ.Data;
using AutoTJ.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Repositories;

public class FavoriteRepository : IFavoriteRepository
{
    private readonly ApplicationDbContext _dbContext;

    public FavoriteRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Favorite>> GetByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Favorites
            .AsNoTracking()
            .Include(favorite => favorite.Car).ThenInclude(car => car.Images)
            .Include(favorite => favorite.Car).ThenInclude(car => car.User)
            .Where(favorite => favorite.UserId == userId)
            .OrderByDescending(favorite => favorite.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Guid>> GetCarIdsByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Favorites
            .AsNoTracking()
            .Where(favorite => favorite.UserId == userId)
            .Select(favorite => favorite.CarId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Favorite?> GetAsync(Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        return await _dbContext.Favorites
            .FirstOrDefaultAsync(
                favorite => favorite.UserId == userId && favorite.CarId == carId,
                cancellationToken);
    }

    public async Task<Favorite?> GetWithCarAsync(Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        return await _dbContext.Favorites
            .AsNoTracking()
            .Include(favorite => favorite.Car).ThenInclude(car => car.Images)
            .Include(favorite => favorite.Car).ThenInclude(car => car.User)
            .FirstOrDefaultAsync(
                favorite => favorite.UserId == userId && favorite.CarId == carId,
                cancellationToken);
    }

    public async Task AddAsync(Favorite favorite, CancellationToken cancellationToken)
    {
        await _dbContext.Favorites.AddAsync(favorite, cancellationToken);
    }

    public void Remove(Favorite favorite)
    {
        _dbContext.Favorites.Remove(favorite);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
