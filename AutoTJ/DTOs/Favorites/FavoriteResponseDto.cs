using AutoTJ.DTOs.Cars;

namespace AutoTJ.DTOs.Favorites;

public class FavoriteResponseDto
{
    public Guid Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public CarResponseDto Car { get; set; } = null!;
}
