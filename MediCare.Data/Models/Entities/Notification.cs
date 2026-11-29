using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

// Stores in-app (SignalR) notifications and also scheduled SMS / Email reminders
public class Notification : BaseEntity
{
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public NotificationChannel Channel { get; set; } = NotificationChannel.InApp;
    public NotificationType Type { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;

    // For reminders: when the background job should send it
    public DateTime? ScheduledFor { get; set; }
    public DateTime? SentAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
