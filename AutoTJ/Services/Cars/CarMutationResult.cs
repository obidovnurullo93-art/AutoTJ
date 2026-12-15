using AutoTJ.DTOs.Cars;

namespace AutoTJ.Services.Cars;

public record CarMutationResult(
    CarMutationStatus Status,
    CarResponseDto? Car = null,
    IReadOnlyCollection<string>? RemovedImageUrls = null)
{
    public static CarMutationResult Success(CarResponseDto car, IReadOnlyCollection<string>? removedImageUrls = null) =>
        new(CarMutationStatus.Success, car, removedImageUrls);

    public static CarMutationResult NotFound() => new(CarMutationStatus.NotFound);

    public static CarMutationResult Forbidden() => new(CarMutationStatus.Forbidden);

    public static CarMutationResult InvalidStatus() => new(CarMutationStatus.InvalidStatus);

    public static CarMutationResult InvalidImages() => new(CarMutationStatus.InvalidImages);

    public static CarMutationResult Deleted(IReadOnlyCollection<string> removedImageUrls) =>
        new(CarMutationStatus.Success, RemovedImageUrls: removedImageUrls);

    public static CarMutationResult HasRelatedMessages() => new(CarMutationStatus.HasRelatedMessages);
}
