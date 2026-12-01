using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Notification;
using NotificationEntity = MediCare.Data.Models.Entities.Notification;

namespace MediCare.Services.Interfaces;

/// <summary>
/// Factory pattern: one place that decides, for each NotificationType,
/// who receives the notification and what its title and message say.
/// </summary>
public interface INotificationFactory
{
    /// <param name="channel">InApp (default) for the bell; Sms / Email for reminders sent by T26.</param>
    /// <param name="scheduledFor">For reminders: when the background job should send it (UTC).</param>
    NotificationEntity Create(
        NotificationType type,
        AppointmentNotificationData data,
        NotificationChannel channel = NotificationChannel.InApp,
        DateTime? scheduledFor = null);
}
