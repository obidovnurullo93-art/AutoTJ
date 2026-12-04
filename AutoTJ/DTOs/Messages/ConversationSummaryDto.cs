namespace AutoTJ.DTOs.Messages;

public class ConversationSummaryDto
{
    public Guid CarId { get; set; }

    public string CarTitle { get; set; } = string.Empty;

    public string? CarPhotoUrl { get; set; }

    public Guid OtherUserId { get; set; }

    public string OtherUserName { get; set; } = string.Empty;

    public string? OtherUserAvatarUrl { get; set; }

    public MessageResponseDto? LastMessage { get; set; }

    public int UnreadCount { get; set; }
}
