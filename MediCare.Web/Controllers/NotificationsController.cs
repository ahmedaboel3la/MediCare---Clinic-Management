using System.Security.Claims;
using MediCare.Data.Models.Enums;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationEntity = MediCare.Data.Models.Entities.Notification;

namespace MediCare.Web.Controllers;

/// <summary>JSON endpoints used by the notification bell (wwwroot/js/notifications.js).</summary>
[Authorize]
public class NotificationsController(INotificationService notificationService, IWebHostEnvironment environment) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /Notifications/Recent
    [HttpGet]
    public async Task<IActionResult> Recent()
        => Json(new
        {
            unreadCount = await notificationService.GetUnreadCountAsync(UserId),
            items = await notificationService.GetRecentAsync(UserId)
        });

    // POST /Notifications/MarkRead/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id)
    {
        if (!await notificationService.MarkAsReadAsync(UserId, id))
            return NotFound();

        return Json(new { unreadCount = await notificationService.GetUnreadCountAsync(UserId) });
    }

    // POST /Notifications/MarkAllRead
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        await notificationService.MarkAllAsReadAsync(UserId);
        return Json(new { unreadCount = 0 });
    }

    // POST /Notifications/SendTest  — Development only: sends yourself a notification to try the bell.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTest()
    {
        if (!environment.IsDevelopment())
            return NotFound();

        var sent = await notificationService.SendAsync(new NotificationEntity
        {
            UserId = UserId,
            Channel = NotificationChannel.InApp,
            Type = NotificationType.Reminder,
            Title = "Test notification",
            Message = $"Sent at {DateTime.Now:HH:mm:ss}. If you see this as a toast, SignalR works.",
            CreatedAt = DateTime.UtcNow
        });

        return Json(new { sent = sent is not null });
    }
}
