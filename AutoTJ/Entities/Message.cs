namespace AutoTJ.Entities;

public class Message
{
    public Guid Id { get; set; }

    public Guid SenderId { get; set; }

    public Guid ReceiverId { get; set; }

    public Guid CarId { get; set; }

    public MessageType Type { get; set; } = MessageType.Text;

    public string Text { get; set; } = string.Empty;

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public MessageStatus Status { get; set; } = MessageStatus.Sent;

    public Car Car { get; set; } = null!;

    public ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
}
