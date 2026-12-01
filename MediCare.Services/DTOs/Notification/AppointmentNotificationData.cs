using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Notification;

/// <summary>
/// Everything the NotificationFactory needs to write an appointment notification.
/// The caller (AppointmentService, T15/T22) fills it from the Appointment it already loaded.
/// </summary>
public record AppointmentNotificationData
{
    public int AppointmentId { get; init; }

    public string PatientUserId { get; init; } = string.Empty;
    public string PatientName { get; init; } = string.Empty;

    public string DoctorUserId { get; init; } = string.Empty;
    public string DoctorName { get; init; } = string.Empty;

    public DateTime AppointmentDate { get; init; }
    public TimeSpan StartTime { get; init; }
    public AppointmentType AppointmentType { get; init; }

    /// <summary>Only for AppointmentRejected.</summary>
    public string? RejectionReason { get; init; }

    /// <summary>Only for AppointmentCancelled: true = patient cancelled (doctor is told), false = doctor cancelled.</summary>
    public bool CancelledByPatient { get; init; }
}
