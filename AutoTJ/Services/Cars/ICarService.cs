using AutoTJ.DTOs.Cars;
using AutoTJ.Entities;

namespace AutoTJ.Services.Cars;

public interface ICarService
{
    Task<IReadOnlyCollection<CarResponseDto>> GetPublishedAsync(CarSearchQuery query, CancellationToken cancellationToken);

    Task<CarFilterOptionsDto> GetFilterOptionsAsync(string? brand, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CarResponseDto>> GetMyCarsAsync(Guid userId, CancellationToken cancellationToken);

    Task<CarResponseDto?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<CarResponseDto> CreateAsync(Guid userId, CreateCarDto dto, CancellationToken cancellationToken);

    Task<CarMutationResult> GetForEditAsync(Guid userId, Guid carId, CancellationToken cancellationToken);

    Task<CarMutationResult> UpdateAsync(Guid userId, Guid carId, UpdateCarDto dto, CancellationToken cancellationToken);

    Task<CarMutationResult> UpdateStatusAsync(Guid userId, Guid carId, ModerationStatus status, CancellationToken cancellationToken);

    Task<CarMutationStatus> DeleteAsync(Guid userId, Guid carId, CancellationToken cancellationToken);
}
