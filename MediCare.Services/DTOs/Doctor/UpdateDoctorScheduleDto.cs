using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctor;

public class UpdateDoctorScheduleDto
{
    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    [Range(5, 240)]
    public int SlotDurationMinutes { get; set; }

    public bool IsDayOff { get; set; }
}