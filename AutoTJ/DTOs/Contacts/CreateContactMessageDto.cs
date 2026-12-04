using System.ComponentModel.DataAnnotations;

namespace AutoTJ.DTOs.Contacts;

public class CreateContactMessageDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Honeypot-поле: невидимо для обычного пользователя в форме. Если оно заполнено —
    /// заявку отправил бот, а не человек.
    /// </summary>
    public string? Website { get; set; }
}
