using System.Security.Claims;
using AutoTJ.DTOs.Messages;
using AutoTJ.Services.Messages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace AutoTJ.Controllers;

[ApiController]
[Route("api/messages")]
[Authorize]
public class MessagesController : ControllerBase
{
    private static readonly Dictionary<string, string> AllowedImageExtensionsByContentType = new()
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    private static readonly Dictionary<string, string> AllowedAudioExtensionsByContentType = new()
    {
        ["audio/webm"] = ".webm",
        ["audio/ogg"] = ".ogg",
        ["audio/mp4"] = ".m4a",
        ["audio/mpeg"] = ".mp3",
        ["audio/wav"] = ".wav",
        ["audio/x-wav"] = ".wav"
    };

    private const long MaxImageSizeBytes = 10 * 1024 * 1024;
    private const long MaxAudioSizeBytes = 15 * 1024 * 1024;
    private const int MaxImageCount = 5;

    private readonly IMessageService _messageService;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public MessagesController(IMessageService messageService, IWebHostEnvironment webHostEnvironment)
    {
        _messageService = messageService;
        _webHostEnvironment = webHostEnvironment;
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<IReadOnlyCollection<ConversationSummaryDto>>> GetConversations(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await _messageService.GetConversationsAsync(userId, cancellationToken));
    }

    [HttpGet("conversations/{carId:guid}/{otherUserId:guid}")]
    public async Task<ActionResult<IReadOnlyCollection<MessageResponseDto>>> GetConversationMessages(
        Guid carId,
        Guid otherUserId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        // Доступ ограничивается самой выборкой: запрос ищет только сообщения между
        // userId (из JWT) и otherUserId — чужую переписку так получить невозможно.
        return Ok(await _messageService.GetConversationMessagesAsync(userId, otherUserId, carId, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<MessageResponseDto>> Send(
        SendMessageDto dto,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _messageService.SendMessageAsync(userId, dto, cancellationToken);

        return result.Status switch
        {
            MessageMutationStatus.ReceiverNotFound => BadRequest(new { message = "Получатель не найден." }),
            MessageMutationStatus.CarNotFound => BadRequest(new { message = "Объявление не найдено." }),
            MessageMutationStatus.Invalid => BadRequest(new { message = result.ErrorMessage }),
            _ => StatusCode(StatusCodes.Status201Created, result.Message)
        };
    }

    [HttpPost("attachments")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<MessageAttachmentUploadResponseDto>> UploadAttachments(
        [FromForm] List<IFormFile> files,
        [FromForm] string kind,
        CancellationToken cancellationToken)
    {
        if (files is null || files.Count == 0)
        {
            return BadRequest(new { message = "Не выбраны файлы для загрузки." });
        }

        var isVoice = string.Equals(kind, "voice", StringComparison.OrdinalIgnoreCase);
        var allowedExtensions = isVoice ? AllowedAudioExtensionsByContentType : AllowedImageExtensionsByContentType;
        var maxSize = isVoice ? MaxAudioSizeBytes : MaxImageSizeBytes;

        if (!isVoice && files.Count > MaxImageCount)
        {
            return BadRequest(new { message = $"Можно отправить не более {MaxImageCount} фотографий за раз." });
        }

        if (isVoice && files.Count > 1)
        {
            return BadRequest(new { message = "Голосовое сообщение может содержать только одну запись." });
        }

        foreach (var file in files)
        {
            if (file.Length == 0 || file.Length > maxSize)
            {
                return BadRequest(new { message = $"Файл \"{file.FileName}\" превышает допустимый размер {maxSize / (1024 * 1024)} МБ." });
            }

            if (!allowedExtensions.ContainsKey(file.ContentType))
            {
                var allowed = isVoice ? "WEBM, OGG, MP3, WAV, M4A" : "JPG, PNG, WEBP";
                return BadRequest(new { message = $"Недопустимый тип файла: {file.FileName}. Разрешены {allowed}." });
            }
        }

        var subfolder = isVoice ? "voice" : "images";
        var uploadsDirectory = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "messages", subfolder);
        Directory.CreateDirectory(uploadsDirectory);

        var urls = new List<string>();
        try
        {
            foreach (var file in files)
            {
                var extension = allowedExtensions[file.ContentType];
                var fileName = $"{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsDirectory, fileName);

                await using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream, cancellationToken);

                urls.Add($"/uploads/messages/{subfolder}/{fileName}");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }

        return Ok(new MessageAttachmentUploadResponseDto { Urls = urls });
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(value, out userId);
    }
}
