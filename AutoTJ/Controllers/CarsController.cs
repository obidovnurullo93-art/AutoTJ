using AutoTJ.DTOs;
using AutoTJ.DTOs.Cars;
using AutoTJ.Extensions;
using AutoTJ.Services.Cars;
using AutoTJ.Services.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace AutoTJ.Controllers;

[ApiController]
[Route("api/cars")]
public class CarsController : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, string> AllowedImageExtensionsByContentType =
        UploadedFileStorage.ImageExtensionsByContentType;

    private const long MaxImageSizeBytes = 10 * 1024 * 1024;
    private const int MaxImageCount = 8;

    private readonly ICarService _carService;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public CarsController(ICarService carService, IWebHostEnvironment webHostEnvironment)
    {
        _carService = carService;
        _webHostEnvironment = webHostEnvironment;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<CarResponseDto>>> GetAll(
        [FromQuery] CarSearchQuery query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _carService.GetPublishedAsync(query, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Клиент (например, браузер при переходе на другую страницу) закрыл
            // запрос раньше, чем EF Core успел его выполнить. Это не ошибка сервера —
            // отвечать уже некому, поэтому просто завершаем запрос без тела ответа.
            return new EmptyResult();
        }
    }

    [HttpGet("filters")]
    [AllowAnonymous]
    public async Task<ActionResult<CarFilterOptionsDto>> GetFilterOptions(
        [FromQuery] string? brand,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _carService.GetFilterOptionsAsync(brand, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpGet("my")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyCollection<CarResponseDto>>> GetMy(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await _carService.GetMyCarsAsync(userId, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<CarResponseDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var car = await _carService.GetPublishedByIdAsync(id, cancellationToken);
            return car is null ? NotFound() : Ok(car);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpGet("{id:guid}/edit")]
    [Authorize]
    public async Task<ActionResult<CarResponseDto>> GetForEdit(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _carService.GetForEditAsync(userId, id, cancellationToken);

            return result.Status switch
            {
                CarMutationStatus.NotFound => NotFound(),
                CarMutationStatus.Forbidden => Forbid(),
                _ => Ok(result.Car)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpPost("images")]
    [Authorize]
    [RequestSizeLimit(100_000_000)]
    public async Task<ActionResult<CarImageUploadResponseDto>> UploadImages(
        [FromForm] List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (files is null || files.Count == 0)
        {
            return BadRequest(new { message = "Не выбраны файлы для загрузки." });
        }

        if (files.Count > MaxImageCount)
        {
            return BadRequest(new { message = $"Можно загрузить не более {MaxImageCount} фотографий." });
        }

        foreach (var file in files)
        {
            if (file.Length == 0 || file.Length > MaxImageSizeBytes)
            {
                return BadRequest(new { message = $"Файл \"{file.FileName}\" превышает допустимый размер 10 МБ." });
            }

            if (!AllowedImageExtensionsByContentType.ContainsKey(file.ContentType))
            {
                return BadRequest(new { message = $"Недопустимый тип файла: {file.FileName}. Разрешены JPG, PNG, WEBP." });
            }
        }

        var uploadsDirectory = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "cars");

        var urls = new List<string>();
        try
        {
            foreach (var file in files)
            {
                var extension = AllowedImageExtensionsByContentType[file.ContentType];
                var fileName = await UploadedFileStorage.SaveAsync(file, uploadsDirectory, extension, cancellationToken);

                urls.Add($"{UploadedFileStorage.CarImagesUrlPrefix}{fileName}");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }

        // Фиксируем принадлежность файлов текущему пользователю — без этой записи
        // CreateAsync/UpdateAsync не смогут подтвердить, что фотографию с этим URL
        // загрузил именно он (см. CarService.AreImagesOwnedByUserAsync).
        await _carService.RegisterUploadedImagesAsync(userId, urls, cancellationToken);

        return Ok(new CarImageUploadResponseDto { Urls = urls });
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<CarResponseDto>> Create(
        CreateCarDto dto,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _carService.CreateAsync(userId, dto, cancellationToken);

            return result.Status switch
            {
                CarMutationStatus.InvalidImages => BadRequest(new { message = "Недопустимая ссылка на фотографию." }),
                _ => CreatedAtAction(nameof(GetById), new { id = result.Car!.Id }, result.Car)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<CarResponseDto>> Update(
        Guid id,
        UpdateCarDto dto,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _carService.UpdateAsync(userId, id, dto, cancellationToken);

            if (result.Status == CarMutationStatus.Success)
            {
                // Файлы удалённых фотографий чистим с диска только теперь — после того,
                // как новый список фото уже успешно сохранён в базе данных.
                DeletePhysicalCarImages(result.RemovedImageUrls);
            }

            return result.Status switch
            {
                CarMutationStatus.NotFound => NotFound(),
                CarMutationStatus.Forbidden => Forbid(),
                CarMutationStatus.InvalidImages => BadRequest(new { message = "Недопустимая ссылка на фотографию." }),
                _ => Ok(result.Car)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize]
    public async Task<ActionResult<CarResponseDto>> UpdateStatus(
        Guid id,
        UpdateCarStatusDto dto,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _carService.UpdateStatusAsync(userId, id, dto.Status, cancellationToken);

            return result.Status switch
            {
                CarMutationStatus.NotFound => NotFound(),
                CarMutationStatus.Forbidden => Forbid(),
                CarMutationStatus.InvalidStatus => BadRequest(new { message = "Недопустимый статус объявления." }),
                _ => Ok(result.Car)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _carService.DeleteAsync(userId, id, cancellationToken);

            if (result.Status == CarMutationStatus.Success)
            {
                // Файлы удаляем с диска только после того, как объявление уже успешно
                // удалено из базы — иначе при сбое сохранения мы бы потеряли фото,
                // на которые всё ещё ссылается существующая запись.
                DeletePhysicalCarImages(result.RemovedImageUrls);
            }

            return result.Status switch
            {
                CarMutationStatus.NotFound => NotFound(),
                CarMutationStatus.Forbidden => Forbid(),
                CarMutationStatus.HasRelatedMessages => Conflict(new { message = "Нельзя удалить объявление: по нему есть переписка с покупателями." }),
                _ => NoContent()
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    private void DeletePhysicalCarImages(IReadOnlyCollection<string>? imageUrls)
    {
        if (imageUrls is null || imageUrls.Count == 0)
        {
            return;
        }

        foreach (var url in imageUrls)
        {
            if (UploadedFileStorage.TryResolvePhysicalPath(
                    url,
                    UploadedFileStorage.CarImagesUrlPrefix,
                    AllowedImageExtensionsByContentType.Values.ToArray(),
                    _webHostEnvironment.WebRootPath,
                    out var fullPath))
            {
                UploadedFileStorage.DeleteIfExists(fullPath);
            }
        }
    }
}
