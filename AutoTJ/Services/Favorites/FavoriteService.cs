using AutoTJ.DTOs.Favorites;
using AutoTJ.Entities;
using AutoTJ.Repositories;
using AutoTJ.Services.Cars;

namespace AutoTJ.Services.Favorites;

public class FavoriteService : IFavoriteService
{
    private readonly IFavoriteRepository _favoriteRepository;
    private readonly ICarRepository _carRepository;

    public FavoriteService(IFavoriteRepository favoriteRepository, ICarRepository carRepository)
    {
        _favoriteRepository = favoriteRepository;
        _carRepository = carRepository;
    }

    public async Task<IReadOnlyCollection<FavoriteResponseDto>> GetMyFavoritesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var favorites = await _favoriteRepository.GetByUserAsync(userId, cancellationToken);
        return favorites.Select(ToResponse).ToArray();
    }

    public Task<IReadOnlyCollection<Guid>> GetMyFavoriteCarIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _favoriteRepository.GetCarIdsByUserAsync(userId, cancellationToken);
    }

    public async Task<FavoriteMutationResult> AddAsync(Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        var existing = await _favoriteRepository.GetAsync(userId, carId, cancellationToken);
        if (existing is not null)
        {
            var existingWithCar = await _favoriteRepository.GetWithCarAsync(userId, carId, cancellationToken);
            return FavoriteMutationResult.AlreadyExists(ToResponse(existingWithCar!));
        }

        var car = await _carRepository.GetByIdAsync(carId, cancellationToken);
        if (car is null)
        {
            return FavoriteMutationResult.CarNotFound();
        }

        var favorite = new Favorite
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CarId = carId,
            CreatedAt = DateTime.UtcNow
        };

        await _favoriteRepository.AddAsync(favorite, cancellationToken);
        await _favoriteRepository.SaveChangesAsync(cancellationToken);

        var favoriteWithCar = await _favoriteRepository.GetWithCarAsync(userId, carId, cancellationToken);
        return FavoriteMutationResult.Success(ToResponse(favoriteWithCar!));
    }

    public async Task<FavoriteMutationStatus> RemoveAsync(Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        var favorite = await _favoriteRepository.GetAsync(userId, carId, cancellationToken);
        if (favorite is null)
        {
            return FavoriteMutationStatus.NotFound;
        }

        _favoriteRepository.Remove(favorite);
        await _favoriteRepository.SaveChangesAsync(cancellationToken);

        return FavoriteMutationStatus.Success;
    }

    private static FavoriteResponseDto ToResponse(Favorite favorite)
    {
        return new FavoriteResponseDto
        {
            Id = favorite.Id,
            CreatedAt = favorite.CreatedAt,
            Car = CarService.ToResponse(favorite.Car)
        };
    }
}
