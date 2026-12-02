using System.Security.Claims;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.DTOs.MedicalRecord;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Patient;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MediCare.Web.Infrastructure.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

/// <summary>
/// Patient area: design by Omnia (T19), real data (T30).
/// Every action works only on the signed-in patient's own data.
/// </summary>
[Authorize(Roles = Roles.Patient)]
public class PatientController(
    IUnitOfWork unitOfWork,
    IPatientService patientService,
    IAppointmentService appointmentService,
    IMedicalRecordService medicalRecordService,
    IPrescriptionService prescriptionService,
    IPortalQueries portal,
    UserManager<ApplicationUser> userManager,
    IWebHostEnvironment environment,
    IStringLocalizer<SharedResource> L) : Controller
{
    private const int MaxRecords = 10;

    // GET /Patient?rx=7  (rx = which prescription to show; latest by default)
    [HttpGet]
    public async Task<IActionResult> Index(int? rx)
    {
        if (await CurrentPatientIdAsync() is not int patientId)
            return Forbid();

        var patient = await patientService.GetPatientDetailsAsync(patientId);
        if (patient is null)
            return NotFound();
        patient.Allergies ??= [];

        // Appointments: upcoming (still Pending / Confirmed and in the future) vs everything else.
        var now = ClinicClock.Now;
        var appointments = (await appointmentService.GetPatientAppointmentsAsync(patientId)).ToList();
        bool IsUpcoming(AppointmentDto a) =>
            a.AppointmentDate.Date + a.StartTime > now
            && a.Status is nameof(AppointmentStatus.Pending) or nameof(AppointmentStatus.Confirmed);

        // Medical history with symptoms, treatment and files (newest first).
        var records = new List<MedicalRecordDetailsDto>();
        foreach (var record in (await medicalRecordService.GetPatientMedicalRecordsAsync(patientId))
                     .OrderByDescending(r => r.VisitDate).Take(MaxRecords))
        {
            if (await medicalRecordService.GetMedicalRecordDetailsAsync(record.Id) is { } details)
                records.Add(details);
        }

        var prescriptions = (await prescriptionService.GetPatientPrescriptionsAsync(patientId))
            .OrderByDescending(p => p.IssuedDate).ToList();
        var selectedId = rx is int id && prescriptions.Any(p => p.Id == id) ? id : prescriptions.FirstOrDefault()?.Id;
        var selected = selectedId is int sid ? await prescriptionService.GetPrescriptionDetailsAsync(sid) : null;

        return View(new PatientProfileViewModel
        {
            Patient = patient,
            Upcoming = appointments.Where(IsUpcoming).OrderBy(a => a.AppointmentDate).ThenBy(a => a.StartTime).ToList(),
            Past = appointments.Where(a => !IsUpcoming(a)).OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime).ToList(),
            Records = records,
            Prescriptions = prescriptions,
            SelectedPrescription = selected,
            Preferences = await LoadPreferencesAsync(),
            PersonalInfo = new PersonalInfoForm
            {
                FullName = patient.FullName,
                PhoneNumber = patient.PhoneNumber ?? string.Empty,
                DateOfBirth = patient.DateOfBirth,
                Gender = Enum.TryParse<Gender>(patient.Gender, out var gender) ? gender : Gender.Male,
                BloodType = patient.BloodType,
                Address = patient.Address,
                EmergencyContact = patient.EmergencyContact,
                MedicalHistorySummary = patient.MedicalHistorySummary
            }
        });
    }

    // ---------- Personal info ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInfo([Bind(Prefix = "PersonalInfo")] PersonalInfoForm form)
    {
        if (await CurrentPatientIdAsync() is not int patientId)
            return Forbid();

        if (form.DateOfBirth.Date >= ClinicClock.Today || form.DateOfBirth.Year < 1900)
            ModelState.AddModelError(nameof(form.DateOfBirth), L["Enter a valid date of birth."]);

        if (!ModelState.IsValid)
            return Fail(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

        // Name and phone live on the login account; the rest on the Patient row.
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Forbid();

        user.FullName = form.FullName.Trim();
        user.PhoneNumber = form.PhoneNumber.Trim();
        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
            return Fail(string.Join(" ", updated.Errors.Select(e => e.Description)));

        await patientService.UpdatePatientAsync(patientId, new UpdatePatientDto
        {
            DateOfBirth = form.DateOfBirth.Date,
            Gender = form.Gender,
            BloodType = Clean(form.BloodType),
            Address = Clean(form.Address),
            EmergencyContact = Clean(form.EmergencyContact),
            MedicalHistorySummary = Clean(form.MedicalHistorySummary)
        });

        return Done(L["Your information was saved."]);
    }

    // ---------- Allergies & conditions ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAllergy(string name, AllergyKind kind)
    {
        if (await CurrentPatientIdAsync() is not int patientId)
            return Forbid();

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            return Fail(L["Enter a name of up to 100 characters."]);

        await patientService.AddPatientAllergyAsync(patientId, new CreatePatientAllergyDto { Name = name.Trim(), Kind = kind });
        return Done(L["Added."]);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAllergy(int id)
    {
        if (await CurrentPatientIdAsync() is not int patientId)
            return Forbid();

        // Only the patient's own entries.
        var allergies = await patientService.GetPatientAllergiesAsync(patientId);
        if (allergies.All(a => a.Id != id))
            return NotFound();

        await patientService.DeletePatientAllergyAsync(id);
        return Done(L["Removed."]);
    }

    // ---------- Notification preferences ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePreferences([Bind(Prefix = "Preferences")] NotificationPreferencesForm form)
    {
        var userId = CurrentUserId;
        var repository = unitOfWork.Repository<NotificationPreference>();
        var preference = await repository.FirstOrDefaultAsync(p => p.UserId == userId);

        if (preference is null)
        {
            preference = new NotificationPreference { UserId = userId };
            await repository.AddAsync(preference);
        }

        preference.SmsEnabled = form.SmsEnabled;
        preference.EmailEnabled = form.EmailEnabled;
        preference.InAppEnabled = form.InAppEnabled;
        preference.ReminderTiming = Enum.IsDefined(form.ReminderTiming) ? form.ReminderTiming : ReminderTiming.Hours24;
        await unitOfWork.SaveChangesAsync();

        return Done(L["Notification preferences saved."]);
    }

    // ---------- Appointments ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var appointment = await appointmentService.GetAppointmentByIdAsync(id);
        if (appointment is null || appointment.PatientId != await CurrentPatientIdAsync())
            return NotFound();

        // Goes through the notifying service (T22): the doctor is told.
        var result = await appointmentService.CancelAppointmentAsync(id);
        return result.Succeeded ? Done(L["Appointment cancelled."]) : Fail(L.Translate(result.Error));
    }

    // ---------- Files ----------

    // GET /Patient/Document/3 — files live outside wwwroot, so they are only reachable through this check.
    [HttpGet]
    public async Task<IActionResult> Document(int id)
    {
        var document = await portal.GetDocumentAsync(id);
        if (document is null || document.PatientId != await CurrentPatientIdAsync())
            return NotFound();

        var path = Path.Combine(environment.ContentRootPath, "Uploads", "MedicalDocuments", Path.GetFileName(document.StoredFileName));
        return System.IO.File.Exists(path) ? PhysicalFile(path, document.ContentType, document.FileName) : NotFound();
    }

    // ---------- Helpers ----------

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<int?> CurrentPatientIdAsync()
        => (await unitOfWork.Patients.GetByUserIdAsync(CurrentUserId))?.Id;

    private async Task<NotificationPreferencesForm> LoadPreferencesAsync()
    {
        var userId = CurrentUserId;
        var preference = await unitOfWork.Repository<NotificationPreference>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId);

        return preference is null
            ? new NotificationPreferencesForm()
            : new NotificationPreferencesForm
            {
                SmsEnabled = preference.SmsEnabled,
                EmailEnabled = preference.EmailEnabled,
                InAppEnabled = preference.InAppEnabled,
                ReminderTiming = preference.ReminderTiming
            };
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private IActionResult Done(string message)
    {
        TempData["StatusMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Fail(string message)
    {
        TempData["ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
