using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.MedicalDocument;
using MediCare.Services.DTOs.MedicalRecord;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Clinical;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediCare.Web.Infrastructure.Localization;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Controllers;

// T25: medical records written by the signed-in doctor, with file attachments (lab results, scans).
// Business rules live in MedicalRecordService / MedicalDocumentService (T24); this controller checks
// ownership, validates uploads and shapes the pages.
[Authorize(Roles = Roles.Doctor)]
public class MedicalRecordsController(
    IPortalQueries portal,
    IMedicalRecordService recordService,
    IMedicalDocumentService documentService,
    IPatientService patientService,
    IAppointmentService appointmentService,
    IWebHostEnvironment environment,
    ILogger<MedicalRecordsController> logger,
    IStringLocalizer<SharedResource> L) : Controller
{
    private static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];
    private const long MaxFileBytes = 10 * 1024 * 1024; // same limit as LocalFileStorageService
    private const int MaxFilesPerUpload = 5;

    public async Task<IActionResult> Index(string? search)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var records = await portal.GetDoctorRecordsAsync(doctorId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            records = records.Where(r => r.PatientName.Contains(term, StringComparison.OrdinalIgnoreCase)
                                         || r.Diagnosis.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return View(new MedicalRecordsIndexViewModel { Search = search, Records = records });
    }

    // GET /MedicalRecords/Create?patientId=1&appointmentId=5
    public async Task<IActionResult> Create(int patientId, int? appointmentId)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();
        if (!await portal.DoctorKnowsPatientAsync(doctorId, patientId))
            return NotFound();

        var model = new MedicalRecordFormViewModel { PatientId = patientId, AppointmentId = appointmentId };
        await FillFormAsync(model, doctorId);
        if (model.Patient is null)
            return NotFound();

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxFilesPerUpload * MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(MedicalRecordFormViewModel model)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();
        if (!await portal.DoctorKnowsPatientAsync(doctorId, model.PatientId))
            return NotFound();

        ValidateFiles(model.Files, nameof(model.Files));

        // One record per appointment (unique in the database): send the doctor to the existing one instead.
        if (model.AppointmentId is int apptId)
        {
            var existing = (await portal.GetPatientAppointmentsWithDoctorAsync(doctorId, model.PatientId))
                .FirstOrDefault(a => a.Id == apptId)?.MedicalRecordId;
            if (existing is int existingId)
            {
                TempData["Error"] = L["This appointment already has a medical record."].Value;
                return RedirectToAction(nameof(Details), new { id = existingId });
            }
        }

        if (!ModelState.IsValid)
        {
            await FillFormAsync(model, doctorId);
            return View(model);
        }

        var created = await recordService.CreateMedicalRecordAsync(model.PatientId, doctorId, new CreateMedicalRecordDto
        {
            AppointmentId = model.AppointmentId,
            Symptoms = model.Symptoms.Trim(),
            Diagnosis = model.Diagnosis.Trim(),
            TreatmentNotes = model.TreatmentNotes?.Trim()
        });

        var recordId = created ? await portal.GetLatestMedicalRecordIdAsync(doctorId, model.PatientId) : null;
        if (recordId is null)
        {
            ModelState.AddModelError(string.Empty,
                L["The record could not be saved. If it is linked to an appointment, make sure the appointment is yours and has no record yet."]);
            await FillFormAsync(model, doctorId);
            return View(model);
        }

        var failedUploads = await UploadAsync(recordId.Value, model.Files, model.DocumentType);

        TempData[failedUploads == 0 ? "Success" : "Error"] = failedUploads == 0
            ? L["Medical record saved."].Value
            : L["Medical record saved, but {0} file(s) could not be uploaded.", failedUploads].Value;
        return RedirectToAction(nameof(Details), new { id = recordId });
    }

    public async Task<IActionResult> Details(int id)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var record = await recordService.GetMedicalRecordDetailsAsync(id);
        if (record is null || record.DoctorId != doctorId)
            return NotFound();

        return View(new MedicalRecordDetailsViewModel
        {
            Record = record,
            Patient = await patientService.GetPatientDetailsAsync(record.PatientId),
            Prescriptions = await portal.GetRecordPrescriptionsAsync(id)
        });
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var record = await recordService.GetMedicalRecordDetailsAsync(id);
        if (record is null || record.DoctorId != doctorId)
            return NotFound();

        ViewData["RecordId"] = id;
        return View(new MedicalRecordFormViewModel
        {
            PatientId = record.PatientId,
            AppointmentId = record.AppointmentId,
            Symptoms = record.Symptoms,
            Diagnosis = record.Diagnosis,
            TreatmentNotes = record.TreatmentNotes,
            Patient = await patientService.GetPatientDetailsAsync(record.PatientId)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MedicalRecordFormViewModel model)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var record = await recordService.GetMedicalRecordDetailsAsync(id);
        if (record is null || record.DoctorId != doctorId)
            return NotFound();

        ModelState.Remove(nameof(model.Files));
        if (!ModelState.IsValid)
        {
            ViewData["RecordId"] = id;
            model.Patient = await patientService.GetPatientDetailsAsync(record.PatientId);
            return View(model);
        }

        var ok = await recordService.UpdateMedicalRecordAsync(id, new UpdateMedicalRecordDto
        {
            Symptoms = model.Symptoms.Trim(),
            Diagnosis = model.Diagnosis.Trim(),
            TreatmentNotes = model.TreatmentNotes?.Trim()
        });

        TempData[ok ? "Success" : "Error"] = ok ? L["Medical record updated."].Value : L["The record could not be updated."].Value;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxFilesPerUpload * MaxFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(int id, List<IFormFile> files, DocumentType documentType)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var details = await recordService.GetMedicalRecordDetailsAsync(id);
        if (details is null || details.DoctorId != doctorId)
            return NotFound();

        if (files.Count == 0)
            ModelState.AddModelError(nameof(files), L["Choose at least one file."]);
        ValidateFiles(files, nameof(files));

        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        var failed = await UploadAsync(id, files, documentType);
        TempData[failed == 0 ? "Success" : "Error"] = failed == 0
            ? L["{0} file(s) uploaded.", files.Count].Value
            : L["{0} file(s) could not be uploaded.", failed].Value;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Files live outside wwwroot, so they can only be downloaded through this check.
    public async Task<IActionResult> Download(int documentId)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var document = await portal.GetDocumentAsync(documentId);
        if (document is null || document.DoctorId != doctorId)
            return NotFound();

        var path = Path.Combine(environment.ContentRootPath, "Uploads", "MedicalDocuments", Path.GetFileName(document.StoredFileName));
        if (!System.IO.File.Exists(path))
            return NotFound();

        return PhysicalFile(path, document.ContentType, document.FileName);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDocument(int documentId)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var document = await portal.GetDocumentAsync(documentId);
        if (document is null || document.DoctorId != doctorId)
            return NotFound();

        var ok = await documentService.DeleteDocumentAsync(documentId);
        TempData[ok ? "Success" : "Error"] = ok ? L["File removed."].Value : L["The file could not be removed."].Value;
        return RedirectToAction(nameof(Details), new { id = document.MedicalRecordId });
    }

    // ---------- Helpers ----------

    private void ValidateFiles(IReadOnlyCollection<IFormFile> files, string field)
    {
        if (files.Count > MaxFilesPerUpload)
            ModelState.AddModelError(field, L["Upload up to {0} files at a time.", MaxFilesPerUpload]);

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                ModelState.AddModelError(field, L["{0}: only PDF, JPG and PNG files are allowed.", file.FileName]);
            else if (file.Length == 0 || file.Length > MaxFileBytes)
                ModelState.AddModelError(field, L["{0}: files must be between 1 byte and 10 MB.", file.FileName]);
        }
    }

    private async Task<int> UploadAsync(int recordId, IEnumerable<IFormFile> files, DocumentType type)
    {
        var failed = 0;
        foreach (var file in files)
        {
            try
            {
                await using var stream = file.OpenReadStream();
                var ok = await documentService.UploadDocumentAsync(recordId, stream, new CreateMedicalDocumentDto
                {
                    FileName = Path.GetFileName(file.FileName),
                    ContentType = file.ContentType,
                    DocumentType = type
                });
                if (!ok) failed++;
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning(ex, "Upload of {FileName} to record {RecordId} failed.", file.FileName, recordId);
                failed++;
            }
        }
        return failed;
    }

    private async Task FillFormAsync(MedicalRecordFormViewModel model, int doctorId)
    {
        model.Patient = await patientService.GetPatientDetailsAsync(model.PatientId);

        if (model.AppointmentId is int appointmentId)
        {
            var appointment = await appointmentService.GetAppointmentByIdAsync(appointmentId);
            if (appointment is not null && appointment.DoctorId == doctorId && appointment.PatientId == model.PatientId)
            {
                model.AppointmentLabel = $"{appointment.AppointmentDate.ToString("ddd d MMM", AppCultures.Display)} · {DateTime.Today.Add(appointment.StartTime).ToString("h:mm tt", AppCultures.Display)}"
                                         + (string.IsNullOrWhiteSpace(appointment.ReasonForVisit) ? "" : $" · {appointment.ReasonForVisit}");
                if (string.IsNullOrEmpty(model.Symptoms) && !string.IsNullOrWhiteSpace(appointment.ReasonForVisit))
                    model.Symptoms = appointment.ReasonForVisit;
            }
            else
            {
                model.AppointmentId = null;
            }
        }
    }
}
