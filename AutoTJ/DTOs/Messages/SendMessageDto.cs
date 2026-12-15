using System.ComponentModel.DataAnnotations;
using AutoTJ.Entities;

namespace AutoTJ.DTOs.Messages;

public class SendMessageDto
{
    [Required]
    public Guid CarId { get; set; }

    [Required]
    public Guid ReceiverId { get; set; }

    public MessageType Type { get; set; } = MessageType.Text;

    [MaxLength(2000)]
    public string? Text { get; set; }

    [MaxLength(5)]
    public List<string> AttachmentUrls { get; set; } = [];
}
