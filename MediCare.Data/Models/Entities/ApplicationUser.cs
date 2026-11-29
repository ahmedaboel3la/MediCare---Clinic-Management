using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models;

// Inherits IdentityUser (string Id, Email, PhoneNumber, PasswordHash...)
public class ApplicationUser : Microsoft.AspNetCore.Identity.IdentityUser
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? ProfileImagePath { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation (a user is either a Doctor or a Patient; Admin has neither)
    public Doctor? DoctorProfile { get; set; }
    public Patient? PatientProfile { get; set; }
    public NotificationPreference? NotificationPreference { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
