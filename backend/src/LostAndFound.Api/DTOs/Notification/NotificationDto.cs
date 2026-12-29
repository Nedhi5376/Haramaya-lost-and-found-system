namespace LostAndFound.Api.DTOs.Notification;

public class NotificationDto
{
    public int NotificationId { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class MarkNotificationReadDto
{
    public int NotificationId { get; set; }
}

public class MarkAllNotificationsReadDto
{
    public bool MarkAll { get; set; } = true;
}