
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Appointment;

public class UpdateAppointmentStatusDto
{
    [Required]
    public AppointmentStatus Status { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }
}
