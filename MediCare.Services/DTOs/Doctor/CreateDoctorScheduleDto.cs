using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctor;

public class CreateDoctorScheduleDto
{
    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    [Range(5, 240)]
    public int SlotDurationMinutes { get; set; } = 30;

    public bool IsDayOff { get; set; }
}