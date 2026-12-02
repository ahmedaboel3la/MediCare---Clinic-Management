using System.Globalization;
using System.Text.Json;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.DoctorDashboard;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediCare.Web.Infrastructure.Localization;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Controllers;

// T21: the doctor's dashboard with real data.
//  - Index:        stats, pending requests, working hours, calendar (T17)
//  - Events:       JSON feed for FullCalendar
//  - Appointment:  JSON details + quick patient info for the calendar modal
//  - UpdateStatus: Confirm / Reject / Complete (AppointmentService enforces the rules)
//  - Appointments: list view with filters
//  - WorkingHours: weekly schedule + vacations
// Every action works only on the signed-in doctor's own data.
[Authorize(Roles = Roles.Doctor)]
public class DoctorDashboardController(
    IPortalQueries portal,
    IAppointmentService appointmentService,
    IDoctorService doctorService,
    IPatientService patientService,
    IPrescriptionService prescriptionService,
    IStringLocalizer<SharedResource> L) : Controller
{
    // Display-only formatting (day / month names) in the current language; never used for parsing.
    private static CultureInfo En => AppCultures.IsArabic ? CultureInfo.GetCultureInfo(AppCultures.Arabic) : CultureInfo.GetCultureInfo("en-GB");

    // ---------- Dashboard ----------

    public async Task<IActionResult> Index()
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        var doctor = await doctorService.GetDoctorByIdAsync(doctorId);
        var now = ClinicClock.Now;
        var today = now.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);          // Sunday
        var weekEnd = weekStart.AddDays(7);

        var upcoming = await portal.GetDoctorAppointmentsAsync(doctorId, weekStart, today.AddDays(90));
        var active = upcoming.Where(a => a.Status is not (AppointmentStatus.Rejected or AppointmentStatus.Cancelled)).ToList();

        var todays = active.Where(a => a.Start.Date == today).ToList();
        var pending = active.Where(a => a.Status == AppointmentStatus.Pending && a.Start > now).OrderBy(a => a.Start).ToList();
        var thisWeek = active.Where(a => a.Start >= weekStart && a.Start < weekEnd).ToList();

        var prescriptions = await prescriptionService.GetDoctorPrescriptionsAsync(doctorId);
        var weekStartUtc = weekStart - (ClinicClock.Now - DateTime.UtcNow);   // IssuedDate is stored in UTC
        var prescriptionsThisWeek = prescriptions.Count(p => p.IssuedDate >= weekStartUtc);

        var schedules = (await doctorService.GetDoctorSchedulesAsync(doctorId)).ToList();
        var vacations = await doctorService.GetDoctorVacationsAsync(doctorId);

        var firstName = (doctor?.FullName ?? L["Doctor"]).Replace("Dr.", "").Trim().Split(' ')[0];

        var model = new DoctorDashboardViewModel
        {
            DoctorName = doctor?.FullName ?? L["Doctor"],
            Greeting = now.Hour < 12 ? L["Good morning, Dr. {0}", firstName]
                : now.Hour < 17 ? L["Good afternoon, Dr. {0}", firstName]
                : L["Good evening, Dr. {0}", firstName],
            DateLine = today.ToString("dddd, d MMMM", En) + (doctor is null ? "" : " · " + L["{0} branch", L[doctor.BranchName].Value]),
            Stats =
            [
                new StatCard(L["Today's appointments"], todays.Count.ToString(),
                    L["{0} remaining today", todays.Count(a => a.Start > now)]),
                new StatCard(L["Pending requests"], pending.Count.ToString(), L["Awaiting your confirmation"]),
                new StatCard(L["Patients this week"], thisWeek.Select(a => a.PatientId).Distinct().Count().ToString(),
                    $"{weekStart.ToString("d MMM", En)} – {weekEnd.AddDays(-1).ToString("d MMM", En)}"),
                new StatCard(L["Prescriptions issued"], prescriptionsThisWeek.ToString(), L["This week"])
            ],
            PendingRequests = pending.Take(5).Select(a => new PendingRequestItem(a.Id, a.PatientName, a.Start, a.Reason)).ToList(),
            NewestRequest = pending.Select(a => new PendingRequestItem(a.Id, a.PatientName, a.Start, a.Reason)).FirstOrDefault(),
            WorkingHours = BuildWorkingHoursSummary(schedules, vacations, today),
            Calendar = BuildCalendarSettings(schedules)
        };

        return View(model);
    }

    // GET /DoctorDashboard/Events?start=...&end=...  (FullCalendar sends the visible range)
    [HttpGet]
    public async Task<IActionResult> Events(DateTime start, DateTime end)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();
        if (end <= start)
            return Json(Array.Empty<CalendarEventViewModel>());

        var rows = await portal.GetDoctorAppointmentsAsync(doctorId, start, end);

        var events = rows
            .Where(a => a.Status is not (AppointmentStatus.Rejected or AppointmentStatus.Cancelled))
            .Select(a => new CalendarEventViewModel
            {
                Id = a.Id.ToString(),
                Title = a.PatientName,
                Start = a.Start,
                End = a.End,
                Status = a.Status.ToString(),
                Type = a.Type.ToString(),
                Note = string.IsNullOrWhiteSpace(a.Reason) ? TypeLabel(a.Type) : a.Reason
            })
            .ToList();

        var vacations = await doctorService.GetDoctorVacationsAsync(doctorId);
        events.AddRange(vacations
            .Where(v => v.StartDate.Date < end && v.EndDate.Date.AddDays(1) > start)
            .Select(v => new CalendarEventViewModel
            {
                Id = $"vacation-{v.Id}",
                Title = L["Vacation"],
                Start = v.StartDate.Date,
                End = v.EndDate.Date.AddDays(1),
                Kind = "Blocked",
                Display = "background",
                Note = v.Reason ?? L["Bookings blocked"]
            }));

        return Json(events);
    }

    // GET /DoctorDashboard/Appointment/5  → details + quick patient info for the modal
    [HttpGet]
    public async Task<IActionResult> Appointment(int id)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        var appointment = await appointmentService.GetAppointmentByIdAsync(id);
        if (appointment is null || appointment.DoctorId != doctorId)
            return NotFound();

        var patient = await patientService.GetPatientDetailsAsync(appointment.PatientId);
        var start = appointment.AppointmentDate.Date + appointment.StartTime;
        var end = appointment.AppointmentDate.Date + appointment.EndTime;
        var row = (await portal.GetDoctorAppointmentsAsync(doctorId, start.Date, start.Date.AddDays(1)))
            .FirstOrDefault(a => a.Id == id);
        var now = ClinicClock.Now;
        var status = Enum.Parse<AppointmentStatus>(appointment.Status);

        return Json(new AppointmentDetailsJson
        {
            Id = appointment.Id,
            PatientId = appointment.PatientId,
            PatientName = appointment.PatientName,
            When = $"{start.ToString("ddd d MMM", En)} · {start.ToString("h:mm tt", AppCultures.Display)} – {end.ToString("h:mm tt", AppCultures.Display)}",
            Status = appointment.Status,
            Type = TypeLabel(Enum.Parse<AppointmentType>(appointment.Type)),
            Reason = appointment.ReasonForVisit,
            RejectionReason = appointment.RejectionReason,
            Fee = appointment.Fee,
            Age = patient?.Age,
            Gender = patient?.Gender,
            BloodType = patient?.BloodType,
            Phone = patient?.PhoneNumber,
            MedicalHistory = patient?.MedicalHistorySummary,
            Allergies = patient?.Allergies.Select(a => a.Name).ToList() ?? [],
            CanConfirm = status == AppointmentStatus.Pending && start > now,
            CanReject = status == AppointmentStatus.Pending,
            CanComplete = status == AppointmentStatus.Confirmed && start <= now,
            RecordUrl = row?.MedicalRecordId is int recordId ? Url.Action("Details", "MedicalRecords", new { id = recordId }) : null,
            AddRecordUrl = row?.MedicalRecordId is null
                           && (status == AppointmentStatus.Completed || (status == AppointmentStatus.Confirmed && start <= now))
                ? Url.Action("Create", "MedicalRecords", new { patientId = appointment.PatientId, appointmentId = appointment.Id })
                : null,
            PatientUrl = Url.Action("Details", "DoctorPatients", new { id = appointment.PatientId }) ?? string.Empty
        });
    }

    // POST Confirm / Reject / Complete. Works as a normal form post or via fetch (returns JSON).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? rejectionReason, string? returnUrl)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        string? error = null;
        if (status is not (AppointmentStatus.Confirmed or AppointmentStatus.Rejected or AppointmentStatus.Completed))
        {
            error = L["This status change is not supported."].Value;
        }
        else
        {
            var appointment = await appointmentService.GetAppointmentByIdAsync(id);
            if (appointment is null || appointment.DoctorId != doctorId)
                return NotFound();

            var result = await appointmentService.UpdateAppointmentStatusAsync(id,
                new UpdateAppointmentStatusDto { Status = status, RejectionReason = rejectionReason });
            if (!result.Succeeded)
                error = L.Translate(result.Error);
        }

        var message = error ?? status switch
        {
            AppointmentStatus.Confirmed => L["Appointment confirmed."],
            AppointmentStatus.Rejected => L["Appointment rejected."],
            _ => L["Appointment marked as completed."]
        };

        if (IsAjax())
            return error is null ? Json(new { ok = true, message }) : BadRequest(new { ok = false, message });

        TempData[error is null ? "Success" : "Error"] = message;
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    // ---------- Appointments list ----------

    public async Task<IActionResult> Appointments(DateTime? from, DateTime? to, AppointmentStatus? status)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        var start = (from ?? ClinicClock.Today).Date;
        var end = (to ?? start.AddDays(13)).Date;
        if (end < start)
            (start, end) = (end, start);

        var rows = await portal.GetDoctorAppointmentsAsync(doctorId, start, end.AddDays(1));
        if (status is not null)
            rows = rows.Where(a => a.Status == status).ToList();

        return View(new DoctorAppointmentsViewModel
        {
            From = start,
            To = end,
            Status = status,
            Appointments = rows,
            Now = ClinicClock.Now
        });
    }

    // ---------- Working hours + vacations ----------

    public async Task<IActionResult> WorkingHours()
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        return View(await BuildWorkingHoursViewModelAsync(doctorId));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveWorkingHours(List<DayScheduleInput> days)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        for (var i = 0; i < days.Count; i++)
        {
            if (days[i].IsWorking && days[i].EndTime <= days[i].StartTime)
                ModelState.AddModelError($"Days[{i}].EndTime", L["{0}: end time must be after start time.", En.DateTimeFormat.GetDayName(days[i].DayOfWeek)]);
        }

        if (!ModelState.IsValid)
        {
            var invalid = await BuildWorkingHoursViewModelAsync(doctorId);
            invalid.Days = days;
            return View(nameof(WorkingHours), invalid);
        }

        var existing = (await doctorService.GetDoctorSchedulesAsync(doctorId))
            .GroupBy(s => s.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.First());

        var failed = 0;
        foreach (var day in days)
        {
            if (existing.TryGetValue(day.DayOfWeek, out var schedule))
            {
                var ok = await doctorService.UpdateDoctorScheduleAsync(schedule.Id, new UpdateDoctorScheduleDto
                {
                    DayOfWeek = day.DayOfWeek,
                    StartTime = day.StartTime,
                    EndTime = day.EndTime,
                    SlotDurationMinutes = day.SlotDurationMinutes,
                    IsDayOff = !day.IsWorking
                });
                if (!ok) failed++;
            }
            else if (day.IsWorking)
            {
                var ok = await doctorService.AddDoctorScheduleAsync(doctorId, new CreateDoctorScheduleDto
                {
                    DayOfWeek = day.DayOfWeek,
                    StartTime = day.StartTime,
                    EndTime = day.EndTime,
                    SlotDurationMinutes = day.SlotDurationMinutes,
                    IsDayOff = false
                });
                if (!ok) failed++;
            }
        }

        TempData[failed == 0 ? "Success" : "Error"] = failed == 0
            ? L["Working hours saved."].Value
            : L["{0} day(s) could not be saved. Check the times and try again.", failed].Value;
        return RedirectToAction(nameof(WorkingHours));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVacation([Bind(Prefix = "NewVacation")] VacationInput input)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        if (input.StartDate is DateTime s && input.EndDate is DateTime e)
        {
            if (e.Date < s.Date)
                ModelState.AddModelError("NewVacation.EndDate", L["The end date must be on or after the start date."]);
            if (s.Date < ClinicClock.Today)
                ModelState.AddModelError("NewVacation.StartDate", L["A vacation can't start in the past."]);
        }

        if (!ModelState.IsValid)
        {
            var invalid = await BuildWorkingHoursViewModelAsync(doctorId);
            invalid.NewVacation = input;
            return View(nameof(WorkingHours), invalid);
        }

        var ok = await doctorService.AddDoctorVacationAsync(doctorId, new CreateDoctorVacationDto
        {
            StartDate = input.StartDate!.Value.Date,
            EndDate = input.EndDate!.Value.Date,
            Reason = input.Reason
        });

        TempData[ok ? "Success" : "Error"] = ok ? L["Vacation added. Patients can't book on these dates."].Value : L["The vacation could not be added."].Value;
        return RedirectToAction(nameof(WorkingHours));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVacation(int id)
    {
        if (await CurrentDoctorIdAsync() is not int doctorId)
            return Forbid();

        var owns = (await doctorService.GetDoctorVacationsAsync(doctorId)).Any(v => v.Id == id);
        if (!owns)
            return NotFound();

        var ok = await doctorService.DeleteDoctorVacationAsync(id);
        TempData[ok ? "Success" : "Error"] = ok ? L["Vacation removed."].Value : L["The vacation could not be removed."].Value;
        return RedirectToAction(nameof(WorkingHours));
    }

    // ---------- Helpers ----------

    private Task<int?> CurrentDoctorIdAsync() => portal.GetDoctorIdAsync(User);

    private bool IsAjax() => Request.Headers.XRequestedWith == "XMLHttpRequest";

    private string TypeLabel(AppointmentType type) => type switch
    {
        AppointmentType.Video => L["Video call"],
        AppointmentType.FollowUp => L["Follow-up"],
        _ => L["In-clinic"]
    };

    // Week in clinic order (Sunday first), as used by the Working hours page and the summary card.
    private static readonly DayOfWeek[] ClinicWeek =
        [DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday];

    private async Task<WorkingHoursViewModel> BuildWorkingHoursViewModelAsync(int doctorId)
    {
        var schedules = (await doctorService.GetDoctorSchedulesAsync(doctorId))
            .GroupBy(s => s.DayOfWeek).ToDictionary(g => g.Key, g => g.First());
        var today = ClinicClock.Today;

        return new WorkingHoursViewModel
        {
            Days = ClinicWeek.Select(day => schedules.TryGetValue(day, out var s)
                ? new DayScheduleInput { DayOfWeek = day, IsWorking = !s.IsDayOff, StartTime = s.StartTime, EndTime = s.EndTime, SlotDurationMinutes = s.SlotDurationMinutes }
                : new DayScheduleInput { DayOfWeek = day, IsWorking = false }).ToList(),
            Vacations = (await doctorService.GetDoctorVacationsAsync(doctorId))
                .OrderByDescending(v => v.StartDate)
                .Select(v => new VacationItem(v.Id, v.StartDate, v.EndDate, v.Reason, v.EndDate.Date < today))
                .ToList()
        };
    }

    // Groups days with the same hours: "Sun – Thu  9:00 AM – 6:00 PM", "Friday  Off".
    private WorkingHoursSummary BuildWorkingHoursSummary(
        IReadOnlyCollection<DoctorScheduleDto> schedules, IEnumerable<DoctorVacationDto> vacations, DateTime today)
    {
        var byDay = schedules.GroupBy(s => s.DayOfWeek).ToDictionary(g => g.Key, g => g.First());
        var rows = new List<WorkingHoursRow>();

        if (byDay.Count > 0)
        {
            string HoursOf(DayOfWeek d) => byDay.TryGetValue(d, out var s) && !s.IsDayOff
                ? $"{Time(s.StartTime)} – {Time(s.EndTime)}"
                : "Off";

            var i = 0;
            while (i < ClinicWeek.Length)
            {
                var hours = HoursOf(ClinicWeek[i]);
                var j = i;
                while (j + 1 < ClinicWeek.Length && HoursOf(ClinicWeek[j + 1]) == hours) j++;

                var days = i == j
                    ? En.DateTimeFormat.GetDayName(ClinicWeek[i])
                    : $"{En.DateTimeFormat.GetAbbreviatedDayName(ClinicWeek[i])} – {En.DateTimeFormat.GetAbbreviatedDayName(ClinicWeek[j])}";
                rows.Add(new WorkingHoursRow(days, hours == "Off" ? L["Off"] : hours, hours == "Off"));
                i = j + 1;
            }
        }

        var next = vacations.Where(v => v.EndDate.Date >= today).OrderBy(v => v.StartDate).FirstOrDefault();

        return new WorkingHoursSummary
        {
            Rows = rows,
            UpcomingVacation = next is null ? null
                : L["Vacation: {0} – {1} (bookings blocked)", next.StartDate.ToString("d MMM", En), next.EndDate.ToString("d MMM", En)].Value
        };
    }

    private static CalendarSettings BuildCalendarSettings(IReadOnlyCollection<DoctorScheduleDto> schedules)
    {
        var working = schedules.Where(s => !s.IsDayOff && s.EndTime > s.StartTime).ToList();
        if (working.Count == 0)
            return new CalendarSettings { SlotMinTime = "08:00:00", SlotMaxTime = "20:00:00" };

        var min = TimeSpan.FromHours(Math.Floor(working.Min(s => s.StartTime).TotalHours));
        var max = TimeSpan.FromHours(Math.Ceiling(working.Max(s => s.EndTime).TotalHours));

        var businessHours = working.Select(s => new
        {
            daysOfWeek = new[] { (int)s.DayOfWeek },
            startTime = s.StartTime.ToString(@"hh\:mm"),
            endTime = s.EndTime.ToString(@"hh\:mm")
        });

        return new CalendarSettings
        {
            SlotMinTime = min.ToString(@"hh\:mm\:ss"),
            SlotMaxTime = max >= TimeSpan.FromHours(24) ? "24:00:00" : max.ToString(@"hh\:mm\:ss"),
            BusinessHoursJson = JsonSerializer.Serialize(businessHours)
        };
    }

    private static string Time(TimeSpan t) => DateTime.Today.Add(t).ToString("h:mm tt", AppCultures.Display);
}
