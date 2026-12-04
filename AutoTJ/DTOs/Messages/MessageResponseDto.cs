using AutoTJ.Entities;

namespace AutoTJ.DTOs.Messages;

public class MessageResponseDto
{
    public Guid Id { get; set; }

    public Guid SenderId { get; set; }

    public Guid ReceiverId { get; set; }

    public Guid CarId { get; set; }

    public MessageType Type { get; set; }

    public string Text { get; set; } = string.Empty;

    public IReadOnlyCollection<string> AttachmentUrls { get; set; } = [];

    public DateTime SentAt { get; set; }

    public MessageStatus Status { get; set; }
}
