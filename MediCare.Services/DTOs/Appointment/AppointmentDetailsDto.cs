
namespace MediCare.Services.DTOs.Appointment;

public class AppointmentDetailsDto
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = string.Empty;

    public string SpecializationName { get; set; } = string.Empty;

    public DateTime AppointmentDate { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ReasonForVisit { get; set; }

    public string? Notes { get; set; }

    public string? RejectionReason { get; set; }

    public decimal Fee { get; set; }

    public bool RemindBySms { get; set; }

    public bool RemindByEmail { get; set; }

    public DateTime CreatedAt { get; set; }
}
