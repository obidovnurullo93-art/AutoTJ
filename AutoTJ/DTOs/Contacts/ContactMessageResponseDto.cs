using AutoTJ.Entities;

namespace AutoTJ.DTOs.Contacts;

public class ContactMessageResponseDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    public ContactMessageStatus Status { get; set; }
}
