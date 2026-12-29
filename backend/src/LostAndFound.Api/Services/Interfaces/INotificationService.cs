using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Notification;

namespace LostAndFound.Api.Services.Interfaces;

public interface INotificationService
{
    Task CreateAsync(int userId, string title, string message, string type,
        string? relatedEntityType = null, int? relatedEntityId = null, CancellationToken ct = default);
    Task<PagedResult<NotificationDto>> GetNotificationsAsync(int userId, bool? isRead, int page, int pageSize, CancellationToken ct = default);
    Task MarkReadAsync(int notificationId, int userId, CancellationToken ct = default);
    Task MarkAllReadAsync(int userId, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default);
}