using AutoTJ.DTOs.Favorites;

namespace AutoTJ.Services.Favorites;

public record FavoriteMutationResult(FavoriteMutationStatus Status, FavoriteResponseDto? Favorite = null)
{
    public static FavoriteMutationResult Success(FavoriteResponseDto favorite) => new(FavoriteMutationStatus.Success, favorite);

    public static FavoriteMutationResult AlreadyExists(FavoriteResponseDto favorite) => new(FavoriteMutationStatus.AlreadyExists, favorite);

    public static FavoriteMutationResult CarNotFound() => new(FavoriteMutationStatus.CarNotFound);
}
