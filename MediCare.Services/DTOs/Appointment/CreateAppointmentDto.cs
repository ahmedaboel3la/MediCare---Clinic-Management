
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Appointment;

public class CreateAppointmentDto
{
    [Required]
    public int DoctorId { get; set; }

    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public AppointmentType Type { get; set; }

    [MaxLength(500)]
    public string? ReasonForVisit { get; set; }

    public bool RemindBySms { get; set; }

    public bool RemindByEmail { get; set; }
}
