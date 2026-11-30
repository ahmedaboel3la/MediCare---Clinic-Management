namespace MediCare.Web.Models.DoctorDashboard;

// One item on the doctor's FullCalendar. Property names match what FullCalendar expects
// (id, title, start, end, display) once serialized to camelCase JSON.
// T21 builds these from AppointmentDto (Status/Type use the AppointmentStatus/AppointmentType enum names).
public class CalendarEventViewModel
{
    public string Id { get; set; } = string.Empty;

    // Patient name, or a label such as "Blocked" / "Vacation".
    public string Title { get; set; } = string.Empty;

    public DateTime Start { get; set; }

    public DateTime End { get; set; }

    // "Appointment" or "Blocked" (admin time / vacation).
    public string Kind { get; set; } = "Appointment";

    // AppointmentStatus name: Pending, Confirmed, Rejected, Cancelled, Completed.
    public string? Status { get; set; }

    // AppointmentType name: Clinic, Video, FollowUp.
    public string? Type { get; set; }

    // Short reason shown under the name, e.g. "ECG review".
    public string? Note { get; set; }

    // "background" draws the item as a shaded area instead of a card (used for vacations).
    public string? Display { get; set; }
}
