using System.Security.Claims;
using AutoTJ.DTOs.Users;
using AutoTJ.Entities;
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
    private static readonly Dictionary<string, string> AllowedAvatarExtensionsByContentType = new()
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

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
        Directory.CreateDirectory(uploadsDirectory);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsDirectory, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var previousAvatarPath = ResolveAvatarPhysicalPath(user.AvatarUrl);

        user.AvatarUrl = $"/uploads/avatars/{fileName}";
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // Загруженный файл не привязан к профилю — не оставляем его на диске.
            DeleteFileIfExists(filePath);
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }

        DeleteFileIfExists(previousAvatarPath);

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

        DeleteFileIfExists(avatarPath);

        return NoContent();
    }

    private async Task<User?> GetCurrentUserAsync()
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return null;
        }

        return await _userManager.FindByIdAsync(userId.ToString());
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(value, out userId);
    }

    private string? ResolveAvatarPhysicalPath(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl))
        {
            return null;
        }

        var relative = avatarUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(_webHostEnvironment.WebRootPath, relative);
    }

    private static void DeleteFileIfExists(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
        {
            return;
        }

        try
        {
            System.IO.File.Delete(path);
        }
        catch (IOException)
        {
            // Файл может быть временно занят — это не критично для смены аватара.
        }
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
