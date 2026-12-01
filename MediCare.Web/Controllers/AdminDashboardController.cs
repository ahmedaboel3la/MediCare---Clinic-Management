using System.Globalization;
using MediCare.Data.Models;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Admin;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Admin;
using MediCare.Web.Models.DoctorDashboard;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// T31: admin screens wired to AdminService (T27) + JSON endpoints for the Chart.js charts.
// Report downloads use AdminController.Export (T32, Ahmed). Named AdminDashboard so it doesn't
// clash with the AdminController that Omnia's T28 work is moving into this namespace.
[Authorize(Roles = Roles.Admin)]
public class AdminDashboardController(
    IAdminService adminService,
    IAppointmentService appointmentService,
    IPortalQueries portal,
    UserManager<ApplicationUser> userManager,
    ILogger<AdminDashboardController> logger) : Controller
{
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

    // ---------- Overview ----------

    public async Task<IActionResult> Index(int? year)
    {
        var today = ClinicClock.Today;
        var selectedYear = year ?? today.Year;

        var dashboard = await adminService.GetDashboardAsync();
        var monthly = await adminService.GetMonthlyStatisticsAsync(today.Year);
        var thisMonth = monthly.FirstOrDefault(m => m.Month == today.Month);
        var lastMonth = today.Month == 1
            ? (await adminService.GetMonthlyStatisticsAsync(today.Year - 1)).FirstOrDefault(m => m.Month == 12)
            : monthly.FirstOrDefault(m => m.Month == today.Month - 1);

        return View(new AdminOverviewViewModel
        {
            Year = selectedYear,
            Subtitle = $"{today.ToString("MMMM yyyy", En)} · All branches",
            Stats =
            [
                new StatCard("Appointments this month", (thisMonth?.AppointmentsCount ?? 0).ToString("N0"),
                    Trend(thisMonth?.AppointmentsCount ?? 0, lastMonth?.AppointmentsCount ?? 0)),
                new StatCard("Active doctors", (dashboard.TotalDoctors - dashboard.PendingDoctors).ToString("N0"),
                    $"{dashboard.PendingDoctors} waiting for approval"),
                new StatCard("Patients", dashboard.TotalPatients.ToString("N0"),
                    $"{dashboard.PendingAppointments} pending appointment(s)"),
                new StatCard("Revenue (completed)", $"{dashboard.TotalRevenue:N0} EGP",
                    $"{thisMonth?.Revenue ?? 0:N0} EGP this month")
            ],
            PendingDoctors = await adminService.GetPendingDoctorsAsync(),
            TopDoctors = await adminService.GetTopDoctorsAsync(5)
        });
    }

    // ---------- Chart data (Chart.js) ----------

    [HttpGet]
    public async Task<IActionResult> MonthlyChart(int? year)
    {
        var y = year ?? ClinicClock.Today.Year;
        var data = (await adminService.GetMonthlyStatisticsAsync(y)).ToDictionary(m => m.Month);

        return Json(new ChartData(MonthLabels(),
        [
            new ChartSeries("Appointments", Enumerable.Range(1, 12).Select(m => (decimal)(data.GetValueOrDefault(m)?.AppointmentsCount ?? 0)).ToList()),
            new ChartSeries("Completed", Enumerable.Range(1, 12).Select(m => (decimal)(data.GetValueOrDefault(m)?.CompletedAppointments ?? 0)).ToList())
        ]));
    }

    [HttpGet]
    public async Task<IActionResult> RevenueChart(int? year)
    {
        var y = year ?? ClinicClock.Today.Year;
        var data = (await adminService.GetMonthlyRevenueAsync(y)).ToDictionary(m => m.Month);

        return Json(new ChartData(MonthLabels(),
        [
            new ChartSeries("Revenue (EGP)", Enumerable.Range(1, 12).Select(m => data.GetValueOrDefault(m)?.Revenue ?? 0m).ToList())
        ]));
    }

    [HttpGet]
    public async Task<IActionResult> SpecializationsChart()
    {
        var data = (await adminService.GetSpecializationStatisticsAsync())
            .OrderByDescending(s => s.AppointmentsCount).ThenBy(s => s.SpecializationName).Take(8).ToList();

        return Json(new ChartData(data.Select(s => s.SpecializationName).ToList(),
        [
            new ChartSeries("Appointments", data.Select(s => (decimal)s.AppointmentsCount).ToList()),
            new ChartSeries("Doctors", data.Select(s => (decimal)s.DoctorsCount).ToList())
        ]));
    }

    [HttpGet]
    public async Task<IActionResult> DemographicsChart()
    {
        var data = await adminService.GetPatientDemographicsAsync();
        return Json(new ChartData(data.Select(d => d.Gender).ToList(),
        [
            new ChartSeries("Patients", data.Select(d => (decimal)d.PatientsCount).ToList())
        ]));
    }

    // ---------- Doctors ----------

    public async Task<IActionResult> Doctors(ApprovalStatus? status, string? search)
    {
        var doctors = await portal.GetAllDoctorsAsync();
        var pendingCount = doctors.Count(d => d.ApprovalStatus == ApprovalStatus.Pending);

        if (status is not null)
            doctors = doctors.Where(d => d.ApprovalStatus == status).ToList();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            doctors = doctors.Where(d => d.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                                         || d.Email.Contains(term, StringComparison.OrdinalIgnoreCase)
                                         || d.LicenseNumber.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return View(new AdminDoctorsViewModel { Status = status, Search = search, Doctors = doctors, PendingCount = pendingCount });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveDoctor(int id, string? returnUrl)
    {
        var ok = await adminService.ApproveDoctorAsync(id);
        if (ok) logger.LogInformation("Admin {Admin} approved doctor {DoctorId}.", User.Identity?.Name, id);
        TempData[ok ? "Success" : "Error"] = ok ? "Doctor approved. They can sign in now." : "Only pending doctors can be approved.";
        return BackTo(returnUrl, nameof(Doctors));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectDoctor(int id, string? returnUrl)
    {
        var ok = await adminService.RejectDoctorAsync(id);
        if (ok) logger.LogInformation("Admin {Admin} rejected doctor {DoctorId}.", User.Identity?.Name, id);
        TempData[ok ? "Success" : "Error"] = ok ? "Doctor registration rejected." : "Only pending doctors can be rejected.";
        return BackTo(returnUrl, nameof(Doctors));
    }

    // ---------- Patients ----------

    public async Task<IActionResult> Patients(string? search)
    {
        var patients = await portal.GetAllPatientsAsync();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            patients = patients.Where(p => p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                                           || p.Email.Contains(term, StringComparison.OrdinalIgnoreCase)
                                           || (p.Phone ?? "").Contains(term)).ToList();
        }
        return View(new AdminPatientsViewModel { Search = search, Patients = patients });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPatientActive(int id, bool isActive)
    {
        var patient = (await portal.GetAllPatientsAsync()).FirstOrDefault(p => p.Id == id);
        if (patient is null)
            return NotFound();

        var ok = await adminService.SetPatientActiveAsync(id, isActive);
        if (ok && !isActive && await userManager.FindByIdAsync(patient.UserId) is { } user)
        {
            // Signs the patient out of open sessions at the next security-stamp check.
            await userManager.UpdateSecurityStampAsync(user);
        }

        if (ok) logger.LogInformation("Admin {Admin} set patient {PatientId} active={Active}.", User.Identity?.Name, id, isActive);
        TempData[ok ? "Success" : "Error"] = !ok ? "The patient could not be updated."
            : isActive ? $"{patient.FullName} can sign in again." : $"{patient.FullName} is locked and can no longer sign in.";
        return RedirectToAction(nameof(Patients));
    }

    // ---------- Appointments ----------

    public async Task<IActionResult> Appointments(DateTime? from, DateTime? to, AppointmentStatus? status, AppointmentType? type, int page = 1)
    {
        var model = new AdminAppointmentsViewModel
        {
            From = from, To = to, Status = status, Type = type, Page = Math.Max(1, page)
        };

        model.Appointments = (await appointmentService.SearchAppointmentsAsync(new AppointmentSearchDto
        {
            FromDate = from,
            ToDate = to,
            Status = status,
            Type = type,
            PageNumber = model.Page,
            PageSize = model.PageSize
        })).ToList();

        return View(model);
    }

    // ---------- Specializations ----------

    public async Task<IActionResult> Specializations()
        => View(new AdminSpecializationsViewModel { Specializations = await adminService.GetSpecializationsAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSpecialization([Bind(Prefix = "NewSpecialization")] SpecializationInput input)
    {
        if (!ModelState.IsValid)
            return View(nameof(Specializations), new AdminSpecializationsViewModel
            {
                Specializations = await adminService.GetSpecializationsAsync(),
                NewSpecialization = input
            });

        var created = await adminService.CreateSpecializationAsync(new CreateSpecializationDto
        {
            Name = input.Name.Trim(),
            Description = input.Description?.Trim()
        });

        TempData[created is null ? "Error" : "Success"] = created is null
            ? $"A specialization called \"{input.Name.Trim()}\" may already exist."
            : $"Specialization \"{created.Name}\" added.";
        return RedirectToAction(nameof(Specializations));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSpecialization(int id, SpecializationInput input)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Name must be 2–100 characters.";
            return RedirectToAction(nameof(Specializations));
        }

        var updated = await adminService.UpdateSpecializationAsync(id, new UpdateSpecializationDto
        {
            Name = input.Name.Trim(),
            Description = input.Description?.Trim(),
            IsActive = input.IsActive
        });

        TempData[updated is null ? "Error" : "Success"] = updated is null ? "The specialization could not be updated." : "Specialization updated.";
        return RedirectToAction(nameof(Specializations));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSpecialization(int id)
    {
        var ok = await adminService.DeleteSpecializationAsync(id);
        TempData[ok ? "Success" : "Error"] = ok
            ? "Specialization deleted."
            : "This specialization has doctors, so it can't be deleted. Deactivate it instead.";
        return RedirectToAction(nameof(Specializations));
    }

    // ---------- Reports (downloads go to AdminController.Export) ----------

    public async Task<IActionResult> Reports(int? year)
    {
        var y = year ?? ClinicClock.Today.Year;
        return View(new AdminReportsViewModel
        {
            Year = y,
            Years = Enumerable.Range(ClinicClock.Today.Year - 4, 5).Reverse().ToList(),
            Monthly = await adminService.GetMonthlyStatisticsAsync(y)
        });
    }

    // ---------- Clinic settings ----------

    public async Task<IActionResult> Settings()
        => View(new AdminSettingsViewModel { Settings = await adminService.GetClinicSettingsAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSetting([Bind(Prefix = "NewSetting")] ClinicSettingInput input)
    {
        if (!ModelState.IsValid)
            return View(nameof(Settings), new AdminSettingsViewModel
            {
                Settings = await adminService.GetClinicSettingsAsync(),
                NewSetting = input
            });

        var saved = await adminService.UpsertClinicSettingAsync(new UpsertClinicSettingDto { Key = input.Key, Value = input.Value });
        TempData[saved is null ? "Error" : "Success"] = saved is null ? "The setting could not be saved." : $"Setting \"{saved.Key}\" saved.";
        return RedirectToAction(nameof(Settings));
    }

    // ---------- Helpers ----------

    private IActionResult BackTo(string? returnUrl, string fallbackAction)
        => Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(fallbackAction);

    private static List<string> MonthLabels()
        => Enumerable.Range(1, 12).Select(m => En.DateTimeFormat.GetAbbreviatedMonthName(m)).ToList();

    private static string Trend(int current, int previous)
    {
        if (previous == 0)
            return current == 0 ? "No appointments yet" : "First month with data";
        var change = (current - previous) * 100.0 / previous;
        return $"{(change >= 0 ? "+" : "")}{change:0}% vs last month";
    }
}
