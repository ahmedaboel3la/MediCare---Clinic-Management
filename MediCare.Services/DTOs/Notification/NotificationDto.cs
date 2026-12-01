using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Notification;

/// <summary>What the bell / toast shows. Sent to the browser as JSON.</summary>
public class NotificationDto
{
    public int Id { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public int? AppointmentId { get; set; }
    public DateTime CreatedAt { get; set; }
}
