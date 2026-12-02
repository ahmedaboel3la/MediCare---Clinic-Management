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
using MediCare.Web.Infrastructure.Localization;
using Microsoft.Extensions.Localization;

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
    ILogger<AdminDashboardController> logger,
    IStringLocalizer<SharedResource> L) : Controller
{
    // Display-only formatting (month names) in the current language; never used for parsing.
    private static CultureInfo En => AppCultures.IsArabic ? CultureInfo.GetCultureInfo(AppCultures.Arabic) : CultureInfo.GetCultureInfo("en-GB");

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
            Subtitle = $"{today.ToString("MMMM yyyy", En)} · {L["All branches"]}",
            Stats =
            [
                new StatCard(L["Appointments this month"], (thisMonth?.AppointmentsCount ?? 0).ToString("N0"),
                    Trend(thisMonth?.AppointmentsCount ?? 0, lastMonth?.AppointmentsCount ?? 0)),
                new StatCard(L["Active doctors"], (dashboard.TotalDoctors - dashboard.PendingDoctors).ToString("N0"),
                    L["{0} waiting for approval", dashboard.PendingDoctors]),
                new StatCard(L["Patients"], dashboard.TotalPatients.ToString("N0"),
                    L["{0} pending appointment(s)", dashboard.PendingAppointments]),
                new StatCard(L["Revenue (completed)"], L["{0} EGP", dashboard.TotalRevenue.ToString("N0")],
                    L["{0} EGP this month", (thisMonth?.Revenue ?? 0).ToString("N0")])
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
            new ChartSeries(L["Appointments"], Enumerable.Range(1, 12).Select(m => (decimal)(data.GetValueOrDefault(m)?.AppointmentsCount ?? 0)).ToList()),
            new ChartSeries(L["Completed"], Enumerable.Range(1, 12).Select(m => (decimal)(data.GetValueOrDefault(m)?.CompletedAppointments ?? 0)).ToList())
        ]));
    }

    [HttpGet]
    public async Task<IActionResult> RevenueChart(int? year)
    {
        var y = year ?? ClinicClock.Today.Year;
        var data = (await adminService.GetMonthlyRevenueAsync(y)).ToDictionary(m => m.Month);

        return Json(new ChartData(MonthLabels(),
        [
            new ChartSeries(L["Revenue (EGP)"], Enumerable.Range(1, 12).Select(m => data.GetValueOrDefault(m)?.Revenue ?? 0m).ToList())
        ]));
    }

    [HttpGet]
    public async Task<IActionResult> SpecializationsChart()
    {
        var data = (await adminService.GetSpecializationStatisticsAsync())
            .OrderByDescending(s => s.AppointmentsCount).ThenBy(s => s.SpecializationName).Take(8).ToList();

        return Json(new ChartData(data.Select(s => L[s.SpecializationName].Value).ToList(),
        [
            new ChartSeries(L["Appointments"], data.Select(s => (decimal)s.AppointmentsCount).ToList()),
            new ChartSeries(L["Doctors"], data.Select(s => (decimal)s.DoctorsCount).ToList())
        ]));
    }

    [HttpGet]
    public async Task<IActionResult> DemographicsChart()
    {
        var data = await adminService.GetPatientDemographicsAsync();
        return Json(new ChartData(data.Select(d => L[d.Gender].Value).ToList(),
        [
            new ChartSeries(L["Patients"], data.Select(d => (decimal)d.PatientsCount).ToList())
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
        TempData[ok ? "Success" : "Error"] = ok ? L["Doctor approved. They can sign in now."].Value : L["Only pending doctors can be approved."].Value;
        return BackTo(returnUrl, nameof(Doctors));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectDoctor(int id, string? returnUrl)
    {
        var ok = await adminService.RejectDoctorAsync(id);
        if (ok) logger.LogInformation("Admin {Admin} rejected doctor {DoctorId}.", User.Identity?.Name, id);
        TempData[ok ? "Success" : "Error"] = ok ? L["Doctor registration rejected."].Value : L["Only pending doctors can be rejected."].Value;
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
        TempData[ok ? "Success" : "Error"] = !ok ? L["The patient could not be updated."].Value
            : isActive ? L["{0} can sign in again.", patient.FullName].Value : L["{0} is locked and can no longer sign in.", patient.FullName].Value;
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
            ? L["A specialization called \"{0}\" may already exist.", input.Name.Trim()].Value
            : L["Specialization \"{0}\" added.", created.Name].Value;
        return RedirectToAction(nameof(Specializations));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSpecialization(int id, SpecializationInput input)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = L["Name must be 2–100 characters."].Value;
            return RedirectToAction(nameof(Specializations));
        }

        var updated = await adminService.UpdateSpecializationAsync(id, new UpdateSpecializationDto
        {
            Name = input.Name.Trim(),
            Description = input.Description?.Trim(),
            IsActive = input.IsActive
        });

        TempData[updated is null ? "Error" : "Success"] = updated is null ? L["The specialization could not be updated."].Value : L["Specialization updated."].Value;
        return RedirectToAction(nameof(Specializations));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSpecialization(int id)
    {
        var ok = await adminService.DeleteSpecializationAsync(id);
        TempData[ok ? "Success" : "Error"] = ok
            ? L["Specialization deleted."].Value
            : L["This specialization has doctors, so it can't be deleted. Deactivate it instead."].Value;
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
        TempData[saved is null ? "Error" : "Success"] = saved is null ? L["The setting could not be saved."].Value : L["Setting \"{0}\" saved.", saved.Key].Value;
        return RedirectToAction(nameof(Settings));
    }

    // ---------- Helpers ----------

    private IActionResult BackTo(string? returnUrl, string fallbackAction)
        => Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(fallbackAction);

    private static List<string> MonthLabels()
        => Enumerable.Range(1, 12).Select(m => En.DateTimeFormat.GetAbbreviatedMonthName(m)).ToList();

    private string Trend(int current, int previous)
    {
        if (previous == 0)
            return current == 0 ? L["No appointments yet"] : L["First month with data"];
        var change = (current - previous) * 100.0 / previous;
        return L["{0}% vs last month", $"{(change >= 0 ? "+" : "")}{change:0}"];
    }
}
