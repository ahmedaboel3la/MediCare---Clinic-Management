using System.Globalization;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Notification;
using MediCare.Services.Interfaces;
using NotificationEntity = MediCare.Data.Models.Entities.Notification;

namespace MediCare.Services.Implementations;

public class NotificationFactory : INotificationFactory
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    public NotificationEntity Create(
        NotificationType type,
        AppointmentNotificationData data,
        NotificationChannel channel = NotificationChannel.InApp,
        DateTime? scheduledFor = null)
    {
        var when = FormatWhen(data);
        var doctor = $"Dr. {data.DoctorName}";

        // Who gets it + what it says, per type.
        var (recipientUserId, title, message) = type switch
        {
            NotificationType.AppointmentBooked => (
                data.DoctorUserId,
                "New booking request",
                $"{data.PatientName} requested {Describe(data.AppointmentType)} on {when}."),

            NotificationType.AppointmentConfirmed => (
                data.PatientUserId,
                "Appointment confirmed",
                $"{doctor} confirmed your appointment on {when}."),

            NotificationType.AppointmentRejected => (
                data.PatientUserId,
                "Appointment not accepted",
                $"{doctor} couldn't accept your appointment on {when}."
                    + (string.IsNullOrWhiteSpace(data.RejectionReason) ? "" : $" Reason: {data.RejectionReason.Trim()}")),

            NotificationType.AppointmentCancelled => data.CancelledByPatient
                ? (data.DoctorUserId, "Appointment cancelled", $"{data.PatientName} cancelled the appointment on {when}.")
                : (data.PatientUserId, "Appointment cancelled", $"{doctor} cancelled your appointment on {when}."),

            NotificationType.Reminder => (
                data.PatientUserId,
                "Appointment reminder",
                $"Reminder: your appointment with {doctor} is on {when}."),

            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown notification type.")
        };

        if (string.IsNullOrWhiteSpace(recipientUserId))
            throw new ArgumentException($"Recipient user id is missing for {type}.", nameof(data));

        return new NotificationEntity
        {
            UserId = recipientUserId,
            AppointmentId = data.AppointmentId == 0 ? null : data.AppointmentId,
            Channel = channel,
            Type = type,
            Title = title,
            Message = Truncate(message, 500),   // column is nvarchar(500)
            Status = NotificationStatus.Pending,
            ScheduledFor = scheduledFor,
            CreatedAt = DateTime.UtcNow
        };
    }

    // e.g. "Thu 10 Dec at 10:30 AM"
    private static string FormatWhen(AppointmentNotificationData data)
        => $"{data.AppointmentDate.ToString("ddd d MMM", English)} at {DateTime.Today.Add(data.StartTime).ToString("h:mm tt", English)}";

    private static string Describe(AppointmentType type) => type switch
    {
        AppointmentType.Video => "a video consultation",
        AppointmentType.FollowUp => "a follow-up visit",
        _ => "a clinic visit"
    };

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
