using MediCare.Services.DTOs.Doctor;

namespace MediCare.Web.Models.Booking;

/// <summary>Booking page (T13 design, T20 data): one doctor, real slots, real booking.</summary>
public class BookingViewModel
{
    public DoctorDetailsDto Doctor { get; init; } = new();

    /// <summary>Clinic "today" (Cairo time), so the calendar and the server agree on what is past.</summary>
    public DateTime Today { get; init; }

    /// <summary>How far ahead patients may book.</summary>
    public int BookingWindowDays { get; init; } = 60;

    /// <summary>Set when the patient is moving an existing appointment instead of booking a new one.</summary>
    public RescheduleInfo? Reschedule { get; init; }

    public string Initials => string.Concat(
        Doctor.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
}

public record RescheduleInfo(int AppointmentId, DateTime CurrentStart);
