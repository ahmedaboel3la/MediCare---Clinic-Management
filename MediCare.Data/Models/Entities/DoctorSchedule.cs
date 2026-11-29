using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

// Weekly working hours: one row per working day per doctor
public class DoctorSchedule : BaseEntity
{
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }

    [Range(5, 240)]
    public int SlotDurationMinutes { get; set; } = 30;

    public bool IsDayOff { get; set; }
}
