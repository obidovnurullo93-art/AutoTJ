using AutoTJ.DTOs.Cars;
using AutoTJ.Entities;
using AutoTJ.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Services.Cars;

public class CarService : ICarService
{
    private readonly ICarRepository _carRepository;

    public CarService(ICarRepository carRepository)
    {
        _carRepository = carRepository;
    }

    public async Task<IReadOnlyCollection<CarResponseDto>> GetPublishedAsync(
        CarSearchQuery query,
        CancellationToken cancellationToken)
    {
        var cars = await _carRepository.GetPublishedAsync(query, cancellationToken);
        return cars.Select(car => ToResponse(car)).ToArray();
    }

    public async Task<CarFilterOptionsDto> GetFilterOptionsAsync(string? brand, CancellationToken cancellationToken)
    {
        var brands = await _carRepository.GetDistinctBrandsAsync(cancellationToken);
        var models = await _carRepository.GetDistinctModelsAsync(brand, cancellationToken);
        var bodyTypes = await _carRepository.GetDistinctBodyTypesAsync(cancellationToken);
        var cities = await _carRepository.GetDistinctCitiesAsync(cancellationToken);

        return new CarFilterOptionsDto
        {
            Brands = brands.ToList(),
            Models = models.ToList(),
            BodyTypes = bodyTypes.ToList(),
            Cities = cities.ToList()
        };
    }

    public async Task<IReadOnlyCollection<CarResponseDto>> GetMyCarsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cars = await _carRepository.GetByUserAsync(userId, cancellationToken);
        return cars.Select(car => ToResponse(car)).ToArray();
    }

    public async Task<CarResponseDto?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var car = await _carRepository.GetPublishedByIdAsync(id, cancellationToken);
        if (car is null)
        {
            return null;
        }

        // Счётчик просматривается только при открытии страницы конкретного объявления
        // (этот метод), а не при показе карточек в каталоге/списках (GetPublishedAsync/GetMyCarsAsync).
        await _carRepository.IncrementViewCountAsync(id, cancellationToken);
        car.ViewCount += 1;

        return ToResponse(car);
    }

    public async Task<CarResponseDto> CreateAsync(Guid userId, CreateCarDto dto, CancellationToken cancellationToken)
    {
        // UserId приходит не от клиента: берём его из JWT-токена.
        // Объявления публикуются автоматически сразу после создания.
        var car = new Car
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Status = ModerationStatus.Published,
            Brand = dto.Brand.Trim(),
            Model = dto.Model.Trim(),
            Year = dto.Year,
            Price = dto.Price,
            Mileage = dto.Mileage,
            FuelType = dto.FuelType.Trim(),
            Transmission = dto.Transmission.Trim(),
            BodyType = dto.BodyType.Trim(),
            Condition = dto.Condition.Trim(),
            EngineVolume = dto.EngineVolume,
            Drive = dto.Drive.Trim(),
            Color = dto.Color.Trim(),
            City = dto.City.Trim(),
            Description = dto.Description.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        AddImages(car, dto.Images);

        await _carRepository.AddAsync(car, cancellationToken);
        await _carRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(car, "Объявление успешно опубликовано");
    }

    public async Task<CarMutationResult> GetForEditAsync(Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        var car = await _carRepository.GetByIdAsync(carId, cancellationToken);
        if (car is null)
        {
            return CarMutationResult.NotFound();
        }

        // Владельца всегда проверяем по userId из JWT, а не по значению с клиента —
        // редактировать объявление может только тот, кто его опубликовал.
        if (car.UserId != userId)
        {
            return CarMutationResult.Forbidden();
        }

        return CarMutationResult.Success(ToResponse(car));
    }

    public async Task<CarMutationResult> UpdateAsync(
        Guid userId,
        Guid carId,
        UpdateCarDto dto,
        CancellationToken cancellationToken)
    {
        var car = await _carRepository.GetByIdAsync(carId, cancellationToken);
        if (car is null)
        {
            return CarMutationResult.NotFound();
        }

        if (car.UserId != userId)
        {
            return CarMutationResult.Forbidden();
        }

        car.Brand = dto.Brand.Trim();
        car.Model = dto.Model.Trim();
        car.Year = dto.Year;
        car.Price = dto.Price;
        car.Mileage = dto.Mileage;
        car.FuelType = dto.FuelType.Trim();
        car.Transmission = dto.Transmission.Trim();
        car.BodyType = dto.BodyType.Trim();
        car.Condition = dto.Condition.Trim();
        car.EngineVolume = dto.EngineVolume;
        car.Drive = dto.Drive.Trim();
        car.Color = dto.Color.Trim();
        car.City = dto.City.Trim();
        car.Description = dto.Description.Trim();

        var previousImageUrls = car.Images.Select(image => image.ImageUrl).ToHashSet();

        car.Images.Clear();
        AddImages(car, dto.Images);

        await _carRepository.SaveChangesAsync(cancellationToken);

        // Физически удалять файлы старых фото можно только здесь — после того,
        // как SaveChangesAsync успешно сохранил новый набор в базе. Сам файл
        // удаляет вызывающий контроллер (там же, где и загрузка фото на диск).
        var currentImageUrls = car.Images.Select(image => image.ImageUrl).ToHashSet();
        var removedImageUrls = previousImageUrls.Where(url => !currentImageUrls.Contains(url)).ToArray();

        return CarMutationResult.Success(ToResponse(car, "Объявление обновлено"), removedImageUrls);
    }

    public async Task<CarMutationResult> UpdateStatusAsync(
        Guid userId,
        Guid carId,
        ModerationStatus status,
        CancellationToken cancellationToken)
    {
        var car = await _carRepository.GetByIdAsync(carId, cancellationToken);
        if (car is null)
        {
            return CarMutationResult.NotFound();
        }

        if (car.UserId != userId)
        {
            return CarMutationResult.Forbidden();
        }

        car.Status = status;
        await _carRepository.SaveChangesAsync(cancellationToken);

        var message = status == ModerationStatus.Sold
            ? "Объявление отмечено как проданное"
            : "Объявление возвращено в активные";

        return CarMutationResult.Success(ToResponse(car, message));
    }

    public async Task<CarMutationStatus> DeleteAsync(Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        var car = await _carRepository.GetByIdAsync(carId, cancellationToken);
        if (car is null)
        {
            return CarMutationStatus.NotFound;
        }

        if (car.UserId != userId)
        {
            return CarMutationStatus.Forbidden;
        }

        _carRepository.Remove(car);

        try
        {
            await _carRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // История переписки по объявлению (Message.CarId) защищена DeleteBehavior.Restrict —
            // сообщения не должны исчезать молча вместе с удалённым объявлением.
            return CarMutationStatus.HasRelatedMessages;
        }

        return CarMutationStatus.Success;
    }

    private static void AddImages(Car car, IEnumerable<string> imageUrls)
    {
        // Порядок, в котором пришли URL, определяет главную фотографию: первая
        // валидная ссылка в списке становится обложкой объявления (IsMain).
        // CarImage.Id — Guid без порядка, поэтому порядок строк в выборке из SQL
        // Server не гарантирован, и опираться на позицию в таблице нельзя.
        var isFirst = true;
        foreach (var url in imageUrls)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                continue;
            }

            car.Images.Add(new CarImage { ImageUrl = url.Trim(), IsMain = isFirst });
            isFirst = false;
        }
    }

    public static CarResponseDto ToResponse(Car car, string? message = null)
    {
        return new CarResponseDto
        {
            Id = car.Id,
            UserId = car.UserId,
            Status = car.Status,
            Message = message,
            Brand = car.Brand,
            Model = car.Model,
            Year = car.Year,
            Price = car.Price,
            Mileage = car.Mileage,
            FuelType = car.FuelType,
            Transmission = car.Transmission,
            BodyType = car.BodyType,
            Condition = car.Condition,
            EngineVolume = car.EngineVolume,
            Drive = car.Drive,
            Color = car.Color,
            City = car.City,
            Description = car.Description,
            CreatedAt = car.CreatedAt,
            ViewCount = car.ViewCount,
            // Главная фотография (IsMain) всегда идёт первой — каталог и страница
            // объявления берут обложку как ImageUrls[0].
            ImageUrls = car.Images
                .OrderByDescending(image => image.IsMain)
                .Select(image => image.ImageUrl)
                .ToArray(),
            SellerName = car.User is null
                ? string.Empty
                : $"{car.User.FirstName} {car.User.LastName}".Trim(),
            SellerPhone = car.User?.PhoneNumber
        };
    }
}
