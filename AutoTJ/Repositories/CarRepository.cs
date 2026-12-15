using AutoTJ.Data;
using AutoTJ.DTOs;
using AutoTJ.DTOs.Cars;
using AutoTJ.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Repositories;

public class CarRepository : ICarRepository
{
    // Категории каталога — это не отдельное поле в БД, а группы реально
    // существующих значений BodyType. "Микроавтобусы"/"Грузовые"/"Мотоциклы"/
    // "Спецтехника" пока не встречаются в данных (такие варианты недавно
    // добавлены в форму создания объявления) — до появления таких объявлений
    // эти категории корректно возвращают пустой список, а не фиктивные данные.
    private static readonly Dictionary<string, string[]> CategoryBodyTypes = new()
    {
        ["Легковые"] = ["Седан", "Хэтчбек", "Универсал", "Купе", "Минивэн"],
        ["Внедорожники"] = ["Внедорожник"],
        ["Микроавтобусы"] = ["Микроавтобус"],
        ["Грузовые"] = ["Грузовой"],
        ["Мотоциклы"] = ["Мотоцикл"],
        ["Спецтехника"] = ["Спецтехника"]
    };

    private readonly ApplicationDbContext _dbContext;

    public CarRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<Car>> GetPublishedAsync(
        CarSearchQuery query,
        CancellationToken cancellationToken)
    {
        var cars = _dbContext.Cars
            .AsNoTracking()
            .Include(car => car.Images)
            .Include(car => car.User)
            .Where(car => car.Status == ModerationStatus.Published);

        if (query.Brands is { Count: > 0 })
        {
            cars = cars.Where(car => query.Brands.Contains(car.Brand));
        }

        if (query.Models is { Count: > 0 })
        {
            cars = cars.Where(car => query.Models.Contains(car.Model));
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            cars = cars.Where(car => car.City == query.City);
        }

        if (query.PriceFrom.HasValue)
        {
            cars = cars.Where(car => car.Price >= query.PriceFrom.Value);
        }

        if (query.PriceTo.HasValue)
        {
            cars = cars.Where(car => car.Price <= query.PriceTo.Value);
        }

        if (query.YearFrom.HasValue)
        {
            cars = cars.Where(car => car.Year >= query.YearFrom.Value);
        }

        if (query.YearTo.HasValue)
        {
            cars = cars.Where(car => car.Year <= query.YearTo.Value);
        }

        if (query.MileageFrom.HasValue)
        {
            cars = cars.Where(car => car.Mileage >= query.MileageFrom.Value);
        }

        if (query.MileageTo.HasValue)
        {
            cars = cars.Where(car => car.Mileage <= query.MileageTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Transmission))
        {
            cars = cars.Where(car => car.Transmission == query.Transmission);
        }

        if (!string.IsNullOrWhiteSpace(query.FuelType))
        {
            cars = cars.Where(car => car.FuelType == query.FuelType);
        }

        if (query.EngineVolume.HasValue)
        {
            cars = cars.Where(car => car.EngineVolume == query.EngineVolume.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Drive))
        {
            cars = cars.Where(car => car.Drive == query.Drive);
        }

        if (!string.IsNullOrWhiteSpace(query.Category)
            && CategoryBodyTypes.TryGetValue(query.Category, out var bodyTypes))
        {
            cars = cars.Where(car => bodyTypes.Contains(car.BodyType));
        }

        if (!string.IsNullOrWhiteSpace(query.BodyType))
        {
            cars = cars.Where(car => car.BodyType == query.BodyType);
        }

        cars = ApplySort(cars, query.SortBy);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Свободный текстовый поиск понимает русский, английский и таджикский
            // варианты написания марки/модели (транслитерация и алиасы), что невозможно
            // корректно выразить как SQL-условие — см. CarSearchMatcher. Он применяется
            // к данным, уже отфильтрованным и отсортированным по всем остальным условиям
            // выше, а Skip/Take в этом случае неизбежно выполняются уже в памяти.
            var matched = CarSearchMatcher.Filter(await cars.ToListAsync(cancellationToken), query.Search).ToList();
            var page = matched.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();

            return new PagedResult<Car> { Items = page, TotalCount = matched.Count, Page = query.Page, PageSize = query.PageSize };
        }

        var totalCount = await cars.CountAsync(cancellationToken);
        var items = await cars
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Car> { Items = items, TotalCount = totalCount, Page = query.Page, PageSize = query.PageSize };
    }

    private static IQueryable<Car> ApplySort(IQueryable<Car> cars, string? sortBy) => sortBy switch
    {
        "cheap" => cars.OrderBy(car => car.Price),
        "expensive" => cars.OrderByDescending(car => car.Price),
        _ => cars.OrderByDescending(car => car.CreatedAt)
    };

    public async Task<IReadOnlyCollection<string>> GetDistinctBrandsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Cars
            .AsNoTracking()
            .Where(car => car.Status == ModerationStatus.Published)
            .Select(car => car.Brand)
            .Distinct()
            .OrderBy(brand => brand)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<string>> GetDistinctModelsAsync(string? brand, CancellationToken cancellationToken)
    {
        var models = _dbContext.Cars
            .AsNoTracking()
            .Where(car => car.Status == ModerationStatus.Published);

        if (!string.IsNullOrWhiteSpace(brand))
        {
            models = models.Where(car => car.Brand == brand);
        }

        return await models
            .Select(car => car.Model)
            .Distinct()
            .OrderBy(model => model)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<string>> GetDistinctBodyTypesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Cars
            .AsNoTracking()
            .Where(car => car.Status == ModerationStatus.Published)
            .Select(car => car.BodyType)
            .Distinct()
            .OrderBy(bodyType => bodyType)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<string>> GetDistinctCitiesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Cars
            .AsNoTracking()
            .Where(car => car.Status == ModerationStatus.Published)
            .Select(car => car.City)
            .Distinct()
            .OrderBy(city => city)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Car>> GetByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Cars
            .AsNoTracking()
            .Include(car => car.Images)
            .Include(car => car.User)
            .Where(car => car.UserId == userId)
            .OrderByDescending(car => car.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Car?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        // Фильтр по статусу здесь не нужен: из обычной выдачи каталога (GetPublishedAsync)
        // проданные авто уже скрыты, а эта выборка по конкретному Id используется для
        // страницы объявления — туда можно переходить по прямой ссылке (например, из
        // "Моих объявлений"), и там должна быть видна отметка "Продано", а не 404.
        return await _dbContext.Cars
            .AsNoTracking()
            .Include(car => car.Images)
            .Include(car => car.User)
            .FirstOrDefaultAsync(car => car.Id == id, cancellationToken);
    }

    public async Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Cars
            .Include(car => car.Images)
            .FirstOrDefaultAsync(car => car.Id == id, cancellationToken);
    }

    public Task<bool> HasRelatedMessagesAsync(Guid carId, CancellationToken cancellationToken)
    {
        return _dbContext.Messages.AnyAsync(message => message.CarId == carId, cancellationToken);
    }

    public async Task IncrementViewCountAsync(Guid id, CancellationToken cancellationToken)
    {
        await _dbContext.Cars
            .Where(car => car.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(car => car.ViewCount, car => car.ViewCount + 1),
                cancellationToken);
    }

    public async Task AddAsync(Car car, CancellationToken cancellationToken)
    {
        await _dbContext.Cars.AddAsync(car, cancellationToken);
    }

    public void Remove(Car car)
    {
        _dbContext.Cars.Remove(car);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<string>> GetOwnedUploadedImageFileNamesAsync(
        Guid userId, IReadOnlyCollection<string> fileNames, CancellationToken cancellationToken)
    {
        return await _dbContext.UploadedCarImages
            .AsNoTracking()
            .Where(image => image.UserId == userId && fileNames.Contains(image.FileName))
            .Select(image => image.FileName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddUploadedImagesAsync(IEnumerable<UploadedCarImage> images, CancellationToken cancellationToken)
    {
        await _dbContext.UploadedCarImages.AddRangeAsync(images, cancellationToken);
    }
}
