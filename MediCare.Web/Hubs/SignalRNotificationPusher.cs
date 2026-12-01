using MediCare.Services.DTOs.Notification;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

/// <summary>The SignalR side of INotificationPusher: sends to the user's group on NotificationHub.</summary>
public class SignalRNotificationPusher(IHubContext<NotificationHub> hubContext) : INotificationPusher
{
    public Task PushAsync(string userId, NotificationDto notification, int unreadCount)
        => hubContext.Clients
            .Group(NotificationHub.UserGroup(userId))
            .SendAsync(NotificationHub.NotificationReceived, new { notification, unreadCount });
}
