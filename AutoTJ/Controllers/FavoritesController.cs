using System.Security.Claims;
using AutoTJ.DTOs.Favorites;
using AutoTJ.Services.Favorites;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoTJ.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<FavoriteResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await _favoriteService.GetMyFavoritesAsync(userId, cancellationToken));
    }

    [HttpGet("ids")]
    public async Task<ActionResult<IReadOnlyCollection<Guid>>> GetIds(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await _favoriteService.GetMyFavoriteCarIdsAsync(userId, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<FavoriteResponseDto>> Add(
        FavoriteCreateDto dto,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _favoriteService.AddAsync(userId, dto.CarId, cancellationToken);

        return result.Status switch
        {
            FavoriteMutationStatus.CarNotFound => NotFound(new { message = "Автомобиль не найден." }),
            FavoriteMutationStatus.AlreadyExists => Ok(result.Favorite),
            _ => StatusCode(StatusCodes.Status201Created, result.Favorite)
        };
    }

    [HttpDelete("{carId:guid}")]
    public async Task<IActionResult> Remove(Guid carId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var status = await _favoriteService.RemoveAsync(userId, carId, cancellationToken);

        return status switch
        {
            FavoriteMutationStatus.NotFound => NotFound(),
            _ => NoContent()
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(value, out userId);
    }
}
