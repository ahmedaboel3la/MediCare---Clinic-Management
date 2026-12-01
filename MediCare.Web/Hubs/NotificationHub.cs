using MediCare.Data.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

/// <summary>
/// Real-time channel between the server and each signed-in browser tab (T18).
/// The browser only listens; the server sends with IHubContext (see SignalRNotificationPusher).
///
/// Groups:
///   user:{userId}  - every open tab of one user (a user can have several tabs / devices)
///   role:{role}    - everyone in a role, e.g. tell all admins about a new doctor registration
/// </summary>
[Authorize]
public class NotificationHub : Hub
{
    public const string Path = "/hubs/notifications";

    /// <summary>Name of the client-side event: connection.on("notificationReceived", ...)</summary>
    public const string NotificationReceived = "notificationReceived";

    public static string UserGroup(string userId) => $"user:{userId}";
    public static string RoleGroup(string role) => $"role:{role}";

    public override async Task OnConnectedAsync()
    {
        // UserIdentifier = the NameIdentifier claim that Identity puts in the cookie (AspNetUsers.Id).
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));

        foreach (var role in new[] { Roles.Admin, Roles.Doctor, Roles.Patient })
        {
            if (Context.User?.IsInRole(role) == true)
                await Groups.AddToGroupAsync(Context.ConnectionId, RoleGroup(role));
        }

        await base.OnConnectedAsync();
        // No OnDisconnected cleanup needed: SignalR drops a closed connection from its groups.
    }
}
