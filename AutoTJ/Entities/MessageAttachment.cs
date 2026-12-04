namespace AutoTJ.Entities;

public class MessageAttachment
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public string Url { get; set; } = string.Empty;

    public Message Message { get; set; } = null!;
}
