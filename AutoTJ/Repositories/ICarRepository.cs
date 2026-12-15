using AutoTJ.DTOs;
using AutoTJ.DTOs.Cars;
using AutoTJ.Entities;

namespace AutoTJ.Repositories;

public interface ICarRepository
{
    Task<PagedResult<Car>> GetPublishedAsync(CarSearchQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<string>> GetDistinctBrandsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyCollection<string>> GetDistinctModelsAsync(string? brand, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<string>> GetDistinctBodyTypesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyCollection<string>> GetDistinctCitiesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Car>> GetByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<Car?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> HasRelatedMessagesAsync(Guid carId, CancellationToken cancellationToken);

    Task IncrementViewCountAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Car car, CancellationToken cancellationToken);

    void Remove(Car car);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Из переданных имён файлов возвращает только те, что были загружены именно
    /// этим пользователем (см. <see cref="UploadedCarImage"/>) — используется, чтобы
    /// запретить добавление в объявление фотографии, загруженной другим пользователем.
    /// </summary>
    Task<IReadOnlyCollection<string>> GetOwnedUploadedImageFileNamesAsync(
        Guid userId, IReadOnlyCollection<string> fileNames, CancellationToken cancellationToken);

    Task AddUploadedImagesAsync(IEnumerable<UploadedCarImage> images, CancellationToken cancellationToken);
}
