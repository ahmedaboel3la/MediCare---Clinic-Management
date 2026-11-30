namespace MediCare.Services.DTOs.Doctor;

public class DoctorScheduleDto
{
    public int Id { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public int SlotDurationMinutes { get; set; }

    public bool IsDayOff { get; set; }
}