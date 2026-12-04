using AutoTJ.DTOs.Favorites;

namespace AutoTJ.Services.Favorites;

public interface IFavoriteService
{
    Task<IReadOnlyCollection<FavoriteResponseDto>> GetMyFavoritesAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Guid>> GetMyFavoriteCarIdsAsync(Guid userId, CancellationToken cancellationToken);

    Task<FavoriteMutationResult> AddAsync(Guid userId, Guid carId, CancellationToken cancellationToken);

    Task<FavoriteMutationStatus> RemoveAsync(Guid userId, Guid carId, CancellationToken cancellationToken);
}
