using AutoTJ.Data;
using AutoTJ.DTOs.Cars;
using AutoTJ.Repositories;
using AutoTJ.Services.Cars;
using AutoTJ.Services.Uploads;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Tests;

public class CarImageOwnershipTests
{
    private static (CarService Service, ApplicationDbContext DbContext) CreateService()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var dbContext = new ApplicationDbContext(options);
        var service = new CarService(new CarRepository(dbContext));
        return (service, dbContext);
    }

    private static CreateCarDto CreateValidCreateDto(params string[] imageUrls) => new()
    {
        Brand = "Toyota",
        Model = "Camry",
        Year = 2020,
        Price = 15000,
        Mileage = 10000,
        FuelType = "Бензин",
        Transmission = "Автомат",
        BodyType = "Седан",
        Condition = "Б/у",
        Drive = "Передний",
        Color = "Белый",
        City = "Душанбе",
        Description = "Test",
        Images = imageUrls.ToList()
    };

    private static UpdateCarDto CreateValidUpdateDto(params string[] imageUrls) => new()
    {
        Brand = "Toyota",
        Model = "Camry",
        Year = 2020,
        Price = 15000,
        Mileage = 10000,
        FuelType = "Бензин",
        Transmission = "Автомат",
        BodyType = "Седан",
        Condition = "Б/у",
        Drive = "Передний",
        Color = "Белый",
        City = "Душанбе",
        Description = "Test",
        Images = imageUrls.ToList()
    };

    private static string NewCarImageUrl() => $"{UploadedFileStorage.CarImagesUrlPrefix}{Guid.NewGuid()}.jpg";

    [Fact]
    public async Task CreateAsync_RejectsExternalUrl()
    {
        var (service, _) = CreateService();

        var result = await service.CreateAsync(
            Guid.NewGuid(), CreateValidCreateDto("https://evil.example.com/photo.jpg"), CancellationToken.None);

        Assert.Equal(CarMutationStatus.InvalidImages, result.Status);
    }

    [Fact]
    public async Task CreateAsync_RejectsPhotoUploadedByAnotherUser()
    {
        var (service, _) = CreateService();
        var owner = Guid.NewGuid();
        var otherUser = Guid.NewGuid();
        var url = NewCarImageUrl();

        // Файл реально существует и был загружен через /api/cars/images, но другим пользователем.
        await service.RegisterUploadedImagesAsync(otherUser, [url], CancellationToken.None);

        var result = await service.CreateAsync(owner, CreateValidCreateDto(url), CancellationToken.None);

        Assert.Equal(CarMutationStatus.InvalidImages, result.Status);
    }

    [Fact]
    public async Task CreateAsync_AcceptsOwnUploadedPhoto()
    {
        var (service, _) = CreateService();
        var owner = Guid.NewGuid();
        var url = NewCarImageUrl();

        await service.RegisterUploadedImagesAsync(owner, [url], CancellationToken.None);

        var result = await service.CreateAsync(owner, CreateValidCreateDto(url), CancellationToken.None);

        Assert.Equal(CarMutationStatus.Success, result.Status);
        Assert.Equal(url, Assert.Single(result.Car!.ImageUrls));
    }

    [Fact]
    public async Task UpdateAsync_RejectsAttachingAnotherUsersExistingCarPhoto()
    {
        var (service, _) = CreateService();
        var victim = Guid.NewGuid();
        var attacker = Guid.NewGuid();
        var victimImageUrl = NewCarImageUrl();

        await service.RegisterUploadedImagesAsync(victim, [victimImageUrl], CancellationToken.None);
        await service.CreateAsync(victim, CreateValidCreateDto(victimImageUrl), CancellationToken.None);

        var attackerCar = await service.CreateAsync(attacker, CreateValidCreateDto(), CancellationToken.None);
        Assert.Equal(CarMutationStatus.Success, attackerCar.Status);

        // Атакующий пытается прописать в своё объявление URL чужой уже существующей
        // фотографии, чтобы затем удалить её "из своего" объявления и заставить сервер
        // удалить физический файл, принадлежащий другому пользователю.
        var result = await service.UpdateAsync(
            attacker, attackerCar.Car!.Id, CreateValidUpdateDto(victimImageUrl), CancellationToken.None);

        Assert.Equal(CarMutationStatus.InvalidImages, result.Status);
    }

    [Fact]
    public async Task UpdateAsync_AllowsKeepingOwnPreviouslyUploadedPhoto()
    {
        var (service, _) = CreateService();
        var owner = Guid.NewGuid();
        var url = NewCarImageUrl();

        await service.RegisterUploadedImagesAsync(owner, [url], CancellationToken.None);
        var created = await service.CreateAsync(owner, CreateValidCreateDto(url), CancellationToken.None);

        var result = await service.UpdateAsync(owner, created.Car!.Id, CreateValidUpdateDto(url), CancellationToken.None);

        Assert.Equal(CarMutationStatus.Success, result.Status);
        Assert.Equal(url, Assert.Single(result.Car!.ImageUrls));
    }
}
