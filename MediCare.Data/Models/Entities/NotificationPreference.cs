using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

public class NotificationPreference : BaseEntity
{
    // 1:1 with ApplicationUser
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public bool SmsEnabled { get; set; } = true;
    public bool EmailEnabled { get; set; } = true;
    public bool InAppEnabled { get; set; } = true;

    public ReminderTiming ReminderTiming { get; set; } = ReminderTiming.Hours24;
}
