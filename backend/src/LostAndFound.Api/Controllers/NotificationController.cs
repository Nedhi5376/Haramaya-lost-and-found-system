using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Notification;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// User notifications: list, mark read, unread count.
/// </summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationController(INotificationService notificationService) => _notificationService = notificationService;

    /// <summary>
    /// List the caller's notifications with pagination and optional read filter.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] bool? isRead,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var userId = User.GetUserId();
        var result = await _notificationService.GetNotificationsAsync(userId, isRead, page, pageSize);
        return Ok(ApiResponse<PagedResult<NotificationDto>>.Ok(result, "Notifications retrieved."));
    }

    /// <summary>
    /// Get the count of unread notifications for the caller.
    /// </summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = User.GetUserId();
        var count = await _notificationService.GetUnreadCountAsync(userId);
        return Ok(ApiResponse<int>.Ok(count, "Unread notification count retrieved."));
    }

    /// <summary>
    /// Mark a single notification as read.
    /// </summary>
    [HttpPatch("{notificationId:int}/read")]
    public async Task<IActionResult> MarkRead(int notificationId)
    {
        var userId = User.GetUserId();
        await _notificationService.MarkReadAsync(notificationId, userId);
        return Ok(ApiResponse<object?>.Ok(null, "Notification marked as read."));
    }

    /// <summary>
    /// Mark all notifications as read for the caller.
    /// </summary>
    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = User.GetUserId();
        await _notificationService.MarkAllReadAsync(userId);
        return Ok(ApiResponse<object?>.Ok(null, "All notifications marked as read."));
    }
}