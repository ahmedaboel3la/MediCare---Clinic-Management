using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

public class Appointment : BaseEntity
{
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    // Date part only is used; time is stored in StartTime / EndTime
    public DateTime AppointmentDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }

    public AppointmentType Type { get; set; } = AppointmentType.Clinic;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [MaxLength(500)]
    public string? ReasonForVisit { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    // Snapshot of the doctor's fee at booking time (keeps old reports correct)
    public decimal Fee { get; set; }

    public bool RemindBySms { get; set; }
    public bool RemindByEmail { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public MedicalRecord? MedicalRecord { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
