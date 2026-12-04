using AutoTJ.Entities;

namespace AutoTJ.Services;

public interface IEmailService
{
    Task SendContactNotificationAsync(ContactMessage message, CancellationToken cancellationToken);
}
