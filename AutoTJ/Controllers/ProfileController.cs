using AutoTJ.DTOs.Users;
using AutoTJ.Entities;
using AutoTJ.Extensions;
using AutoTJ.Services.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AutoTJ.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class ProfileController : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, string> AllowedAvatarExtensionsByContentType =
        UploadedFileStorage.ImageExtensionsByContentType;

    private const long MaxAvatarSizeBytes = 5 * 1024 * 1024;

    private readonly UserManager<User> _userManager;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public ProfileController(UserManager<User> userManager, IWebHostEnvironment webHostEnvironment)
    {
        _userManager = userManager;
        _webHostEnvironment = webHostEnvironment;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileResponseDto>> GetMe()
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(ToResponse(user));
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateMe(UpdateProfileDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        user.PhoneNumber = dto.PhoneNumber.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }

        return Ok(ToResponse(user));
    }

    [HttpPost("me/avatar")]
    [RequestSizeLimit(10_000_000)]
    public async Task<ActionResult<AvatarUploadResponseDto>> UploadAvatar([FromForm] IFormFile file)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Выберите файл для загрузки." });
        }

        if (file.Length > MaxAvatarSizeBytes)
        {
            return BadRequest(new { message = "Размер фотографии не должен превышать 5 МБ." });
        }

        if (!AllowedAvatarExtensionsByContentType.TryGetValue(file.ContentType, out var extension))
        {
            return BadRequest(new { message = "Недопустимый формат файла. Разрешены JPG, PNG, WEBP." });
        }

        var uploadsDirectory = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "avatars");
        var fileName = await UploadedFileStorage.SaveAsync(file, uploadsDirectory, extension, CancellationToken.None);
        var filePath = Path.Combine(uploadsDirectory, fileName);

        var previousAvatarPath = ResolveAvatarPhysicalPath(user.AvatarUrl);

        user.AvatarUrl = $"{UploadedFileStorage.AvatarsUrlPrefix}{fileName}";
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // Загруженный файл не привязан к профилю — не оставляем его на диске.
            UploadedFileStorage.DeleteIfExists(filePath);
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }

        UploadedFileStorage.DeleteIfExists(previousAvatarPath);

        return Ok(new AvatarUploadResponseDto { Url = user.AvatarUrl });
    }

    [HttpDelete("me/avatar")]
    public async Task<IActionResult> RemoveAvatar()
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        var avatarPath = ResolveAvatarPhysicalPath(user.AvatarUrl);
        user.AvatarUrl = null;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }

        UploadedFileStorage.DeleteIfExists(avatarPath);

        return NoContent();
    }

    private async Task<User?> GetCurrentUserAsync()
    {
        if (!User.TryGetUserId(out var userId))
        {
            return null;
        }

        return await _userManager.FindByIdAsync(userId.ToString());
    }

    private string? ResolveAvatarPhysicalPath(string? avatarUrl)
    {
        return UploadedFileStorage.TryResolvePhysicalPath(
            avatarUrl,
            UploadedFileStorage.AvatarsUrlPrefix,
            AllowedAvatarExtensionsByContentType.Values.ToArray(),
            _webHostEnvironment.WebRootPath,
            out var fullPath)
            ? fullPath
            : null;
    }

    private static UserProfileResponseDto ToResponse(User user)
    {
        return new UserProfileResponseDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            AvatarUrl = user.AvatarUrl,
            CreatedAt = user.CreatedAt
        };
    }
}
