using MediCare.Services.DTOs.Notification;

namespace MediCare.Services.Interfaces;

/// <summary>
/// Sends a saved notification to the user's open browser tabs right now.
/// Implemented in MediCare.Web with SignalR, so the Services layer never depends on SignalR itself.
/// </summary>
public interface INotificationPusher
{
    Task PushAsync(string userId, NotificationDto notification, int unreadCount);
}
