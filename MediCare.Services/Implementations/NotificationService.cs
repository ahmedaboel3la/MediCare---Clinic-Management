using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Notification;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationEntity = MediCare.Data.Models.Entities.Notification;

namespace MediCare.Services.Implementations;

public class NotificationService(
    IUnitOfWork unitOfWork,
    INotificationFactory factory,
    INotificationPusher pusher,
    ILogger<NotificationService> logger) : INotificationService
{
    private IGenericRepository<NotificationEntity> Notifications => unitOfWork.Repository<NotificationEntity>();

    public Task<NotificationDto?> NotifyAsync(NotificationType type, AppointmentNotificationData data)
        => SendAsync(factory.Create(type, data));

    public async Task<NotificationDto?> SendAsync(NotificationEntity notification)
    {
        var isInApp = notification.Channel == NotificationChannel.InApp;

        // Respect the user's preference (no preference row = defaults = everything on).
        if (isInApp && !await IsInAppEnabledAsync(notification.UserId))
            return null;

        // 1) Save first, so the bell still shows it after a refresh even if the push fails.
        await Notifications.AddAsync(notification);
        await unitOfWork.SaveChangesAsync();

        var dto = ToDto(notification);
        if (!isInApp)
            return dto;   // SMS / Email stay Pending; the reminder job (T26) sends them.

        // 2) Push to every open tab of that user.
        try
        {
            await pusher.PushAsync(notification.UserId, dto, await GetUnreadCountAsync(notification.UserId));
            notification.Status = NotificationStatus.Sent;
            notification.SentAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            // Not fatal: the notification is saved and appears next time the bell loads.
            logger.LogWarning(ex, "Real-time push failed for notification {NotificationId}.", notification.Id);
            notification.Status = NotificationStatus.Failed;
        }

        await unitOfWork.SaveChangesAsync();
        return dto;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetRecentAsync(string userId, int take = 10)
        => await InAppFor(userId)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Take(Math.Clamp(take, 1, 50))
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Type = n.Type,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                AppointmentId = n.AppointmentId,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();

    public Task<int> GetUnreadCountAsync(string userId)
        => InAppFor(userId).CountAsync(n => !n.IsRead);

    public async Task<bool> MarkAsReadAsync(string userId, int notificationId)
    {
        // Filtering by userId too: nobody can mark someone else's notification.
        var notification = await Notifications.FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);
        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await unitOfWork.SaveChangesAsync();
        }
        return true;
    }

    public Task<int> MarkAllAsReadAsync(string userId)
        => InAppFor(userId)
            .Where(n => !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));

    private IQueryable<NotificationEntity> InAppFor(string userId)
        => Notifications.Query()
            .AsNoTracking()
            .Where(n => n.UserId == userId && n.Channel == NotificationChannel.InApp);

    private async Task<bool> IsInAppEnabledAsync(string userId)
    {
        var preference = await unitOfWork.Repository<NotificationPreference>().Query()
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => (bool?)p.InAppEnabled)
            .FirstOrDefaultAsync();
        return preference ?? true;
    }

    private static NotificationDto ToDto(NotificationEntity n) => new()
    {
        Id = n.Id,
        Type = n.Type,
        Title = n.Title,
        Message = n.Message,
        IsRead = n.IsRead,
        AppointmentId = n.AppointmentId,
        CreatedAt = n.CreatedAt
    };
}
