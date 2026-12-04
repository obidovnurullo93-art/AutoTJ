using AutoTJ.DTOs.Messages;

namespace AutoTJ.Services.Messages;

public record MessageMutationResult(
    MessageMutationStatus Status,
    MessageResponseDto? Message = null,
    string? ErrorMessage = null)
{
    public static MessageMutationResult Success(MessageResponseDto message) => new(MessageMutationStatus.Success, message);

    public static MessageMutationResult ReceiverNotFound() => new(MessageMutationStatus.ReceiverNotFound);

    public static MessageMutationResult CarNotFound() => new(MessageMutationStatus.CarNotFound);

    public static MessageMutationResult Invalid(string errorMessage) => new(MessageMutationStatus.Invalid, ErrorMessage: errorMessage);
}
