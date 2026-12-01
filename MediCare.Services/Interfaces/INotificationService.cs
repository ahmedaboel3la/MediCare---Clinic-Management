using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Notification;
using NotificationEntity = MediCare.Data.Models.Entities.Notification;

namespace MediCare.Services.Interfaces;

public interface INotificationService
{
    /// <summary>
    /// Builds the notification with the factory, saves it and, for InApp, pushes it in real time.
    /// Returns null when the recipient turned in-app notifications off.
    /// This is the method T22 calls when an appointment is booked / confirmed / rejected / cancelled.
    /// </summary>
    Task<NotificationDto?> NotifyAsync(NotificationType type, AppointmentNotificationData data);

    /// <summary>Saves an already-built notification and pushes it if it is InApp.</summary>
    Task<NotificationDto?> SendAsync(NotificationEntity notification);

    Task<IReadOnlyList<NotificationDto>> GetRecentAsync(string userId, int take = 10);
    Task<int> GetUnreadCountAsync(string userId);

    /// <summary>Returns false if the notification doesn't exist or belongs to someone else.</summary>
    Task<bool> MarkAsReadAsync(string userId, int notificationId);
    Task<int> MarkAllAsReadAsync(string userId);
}
