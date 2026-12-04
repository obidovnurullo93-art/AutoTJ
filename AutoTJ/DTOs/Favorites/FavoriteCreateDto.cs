using System.ComponentModel.DataAnnotations;

namespace AutoTJ.DTOs.Favorites;

public class FavoriteCreateDto
{
    [Required]
    public Guid CarId { get; set; }
}
