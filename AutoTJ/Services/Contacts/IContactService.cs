using AutoTJ.DTOs.Contacts;

namespace AutoTJ.Services.Contacts;

public interface IContactService
{
    Task<ContactMessageResponseDto> CreateAsync(CreateContactMessageDto dto, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ContactMessageResponseDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<bool> MarkAsReadAsync(Guid id, CancellationToken cancellationToken);
}
