
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Appointment;

public class RescheduleAppointmentDto
{
    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }
}
