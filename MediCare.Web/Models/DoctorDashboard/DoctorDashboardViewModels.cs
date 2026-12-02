using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Web.Models.DoctorDashboard;

// ---------- Dashboard (T21) ----------

public class DoctorDashboardViewModel
{
    public string DoctorName { get; set; } = string.Empty;
    public string Greeting { get; set; } = "Good morning";
    public string DateLine { get; set; } = string.Empty;   // "Tuesday, 8 December · Downtown branch"

    public IReadOnlyList<StatCard> Stats { get; set; } = [];
    public IReadOnlyList<PendingRequestItem> PendingRequests { get; set; } = [];
    public PendingRequestItem? NewestRequest { get; set; }
    public WorkingHoursSummary WorkingHours { get; set; } = new();
    public CalendarSettings Calendar { get; set; } = new();
}

public record StatCard(string Label, string Value, string Note);

public record PendingRequestItem(int AppointmentId, string PatientName, DateTime Start, string? Reason);

public class WorkingHoursSummary
{
    public IReadOnlyList<WorkingHoursRow> Rows { get; set; } = [];
    public string? UpcomingVacation { get; set; }
}

public record WorkingHoursRow(string Days, string Hours, bool IsOff);

// Passed to doctor-calendar.js as data-* attributes.
public class CalendarSettings
{
    public string SlotMinTime { get; set; } = "09:00:00";
    public string SlotMaxTime { get; set; } = "18:00:00";
    public string BusinessHoursJson { get; set; } = "[]";
}

// ---------- Appointments list ----------

public class DoctorAppointmentsViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public AppointmentStatus? Status { get; set; }
    public IReadOnlyList<MediCare.Web.Services.DoctorAppointmentRow> Appointments { get; set; } = [];
    public DateTime Now { get; set; }
}

// ---------- Working hours + vacations ----------

public class WorkingHoursViewModel
{
    public List<DayScheduleInput> Days { get; set; } = [];
    public IReadOnlyList<VacationItem> Vacations { get; set; } = [];
    public VacationInput NewVacation { get; set; } = new();
}

public class DayScheduleInput
{
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsWorking { get; set; }

    [DataType(DataType.Time)]
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);

    [DataType(DataType.Time)]
    public TimeSpan EndTime { get; set; } = new(17, 0, 0);

    [Range(5, 240)]
    public int SlotDurationMinutes { get; set; } = 30;
}

public record VacationItem(int Id, DateTime StartDate, DateTime EndDate, string? Reason, bool IsPast);

public class VacationInput
{
    [Required, DataType(DataType.Date), Display(Name = "From")]
    public DateTime? StartDate { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "To")]
    public DateTime? EndDate { get; set; }

    [MaxLength(200)]
    public string? Reason { get; set; }
}

// ---------- Appointment details (JSON for the calendar modal) ----------

public class AppointmentDetailsJson
{
    public int Id { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string When { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? RejectionReason { get; set; }
    public decimal Fee { get; set; }

    // Quick patient info
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? BloodType { get; set; }
    public string? Phone { get; set; }
    public string? MedicalHistory { get; set; }
    public IReadOnlyList<string> Allergies { get; set; } = [];

    // What the doctor can do next
    public bool CanConfirm { get; set; }
    public bool CanReject { get; set; }
    public bool CanComplete { get; set; }
    public string? AddRecordUrl { get; set; }
    public string? RecordUrl { get; set; }
    public string PatientUrl { get; set; } = string.Empty;
}
