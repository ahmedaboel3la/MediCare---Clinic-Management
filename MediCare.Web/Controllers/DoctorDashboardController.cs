using MediCare.Web.Models.DoctorDashboard;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// T09/T17: doctor dashboard page and the JSON feed its FullCalendar reads from.
// T12 will add [Authorize(Roles = "Doctor")]; T21 will replace the sample data with the services layer.
public class DoctorDashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    // GET /DoctorDashboard/Events?start=...&end=...
    // FullCalendar calls this whenever the visible date range changes and sends the range as start/end.
    [HttpGet]
    public IActionResult Events(DateTime start, DateTime end)
    {
        var events = SampleEvents()
            .Where(e => e.Start < end && e.End > start)
            .ToList();

        return Json(events);
    }

    // Sample week from the UI design (7–13 Dec 2026). Removed in T21.
    private static IEnumerable<CalendarEventViewModel> SampleEvents()
    {
        static DateTime At(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0);

        return new List<CalendarEventViewModel>
        {
            new() { Id = "1",  Title = "Ahmed Salah",  Start = At(7, 9),       End = At(7, 10),      Status = "Confirmed", Type = "Clinic",   Note = "Check-up" },
            new() { Id = "2",  Title = "Hana Fathy",   Start = At(7, 11),      End = At(7, 13),      Status = "Confirmed", Type = "Clinic",   Note = "ECG review" },
            new() { Id = "3",  Title = "Mostafa Ali",  Start = At(8, 9),       End = At(8, 10),      Status = "Confirmed", Type = "FollowUp", Note = "Follow-up" },
            new() { Id = "4",  Title = "Rana Gamal",   Start = At(8, 12),      End = At(8, 13),      Status = "Confirmed", Type = "Clinic",   Note = "Consultation" },
            new() { Id = "5",  Title = "Ziad Nabil",   Start = At(8, 14),      End = At(8, 16),      Status = "Confirmed", Type = "Clinic",   Note = "Stress test" },
            new() { Id = "6",  Title = "Salma Reda",   Start = At(9, 10),      End = At(9, 11),      Status = "Confirmed", Type = "Video",    Note = "Video call" },
            new() { Id = "7",  Title = "Mona Ibrahim", Start = At(10, 10, 30), End = At(10, 11, 30), Status = "Pending",   Type = "Clinic",   Note = "Chest tightness after exercise" },
            new() { Id = "8",  Title = "Tamer Hosny",  Start = At(10, 13),     End = At(10, 14),     Status = "Confirmed", Type = "Clinic",   Note = "Check-up" },
            new() { Id = "9",  Title = "Blocked",      Start = At(11, 9),      End = At(11, 11),     Kind = "Blocked",                        Note = "Admin time" },
            new() { Id = "10", Title = "Khaled Wahba", Start = At(12, 11),     End = At(12, 12),     Status = "Pending",   Type = "Clinic",   Note = "Blood pressure follow-up" },
            new() { Id = "11", Title = "Dina Sherif",  Start = At(13, 16, 30), End = At(13, 17, 30), Status = "Pending",   Type = "Clinic",   Note = "Second opinion on echo results" },
            new() { Id = "12", Title = "Vacation",     Start = At(24, 0),      End = At(27, 0),      Kind = "Blocked", Display = "background", Note = "Bookings blocked" }
        };
    }
}
