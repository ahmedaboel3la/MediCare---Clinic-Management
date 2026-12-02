using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Prescription;
using MediCare.Services.DTOs.PrescriptionItem;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Clinical;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Controllers;

// T25: prescriptions written by the signed-in doctor. Each prescription belongs to a medical record.
// Details is also the print view (wwwroot/css/print.css hides everything but the prescription).
[Authorize(Roles = Roles.Doctor)]
public class PrescriptionsController(
    IPortalQueries portal,
    IPrescriptionService prescriptionService,
    IMedicalRecordService recordService,
    IPatientService patientService,
    IDoctorService doctorService,
    IStringLocalizer<SharedResource> L) : Controller
{
    private const int MaxItems = 15;

    public async Task<IActionResult> Index(string? search)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var prescriptions = (await prescriptionService.GetDoctorPrescriptionsAsync(doctorId)).ToList();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            prescriptions = prescriptions.Where(p => p.PatientName.Contains(term, StringComparison.OrdinalIgnoreCase)
                                                     || p.PrescriptionNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                                                     || p.Diagnosis.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return View(new PrescriptionsIndexViewModel { Search = search, Prescriptions = prescriptions });
    }

    // GET /Prescriptions/Create?medicalRecordId=3
    public async Task<IActionResult> Create(int medicalRecordId)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var record = await recordService.GetMedicalRecordDetailsAsync(medicalRecordId);
        if (record is null || record.DoctorId != doctorId)
            return NotFound();

        return View(new PrescriptionFormViewModel
        {
            MedicalRecordId = medicalRecordId,
            Diagnosis = record.Diagnosis,
            Patient = await patientService.GetPatientDetailsAsync(record.PatientId),
            VisitDate = record.VisitDate
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PrescriptionFormViewModel model)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var record = await recordService.GetMedicalRecordDetailsAsync(model.MedicalRecordId);
        if (record is null || record.DoctorId != doctorId)
            return NotFound();

        // Rows the doctor added but left completely empty are ignored.
        model.Items = model.Items.Where(i => !IsBlank(i)).ToList();
        ModelState.Clear();
        TryValidateModel(model);

        if (model.Items.Count == 0)
            ModelState.AddModelError(string.Empty, L["Add at least one medication."]);
        if (model.Items.Count > MaxItems)
            ModelState.AddModelError(string.Empty, L["A prescription can have up to {0} medications.", MaxItems]);

        if (!ModelState.IsValid)
        {
            if (model.Items.Count == 0) model.Items.Add(new PrescriptionItemInput());
            model.Patient = await patientService.GetPatientDetailsAsync(record.PatientId);
            model.VisitDate = record.VisitDate;
            return View(model);
        }

        var ok = await prescriptionService.CreatePrescriptionAsync(record.PatientId, doctorId, new CreatePrescriptionDto
        {
            MedicalRecordId = model.MedicalRecordId,
            Diagnosis = model.Diagnosis.Trim(),
            Notes = model.Notes?.Trim(),
            Items = model.Items.Select(i => new CreatePrescriptionItemDto
            {
                MedicationName = i.MedicationName.Trim(),
                Dosage = i.Dosage.Trim(),
                Frequency = i.Frequency.Trim(),
                Duration = i.Duration.Trim()
            }).ToList()
        });

        var prescriptionId = ok ? await portal.GetLatestPrescriptionIdAsync(doctorId, model.MedicalRecordId) : null;
        if (prescriptionId is null)
        {
            TempData["Error"] = L["The prescription could not be saved."].Value;
            return RedirectToAction("Details", "MedicalRecords", new { id = model.MedicalRecordId });
        }

        TempData["Success"] = L["Prescription saved. You can print it now."].Value;
        return RedirectToAction(nameof(Details), new { id = prescriptionId });
    }

    // Also the printable version.
    public async Task<IActionResult> Details(int id)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var prescription = await prescriptionService.GetPrescriptionDetailsAsync(id);
        if (prescription is null || prescription.DoctorId != doctorId)
            return NotFound();

        var doctor = await doctorService.GetDoctorByIdAsync(doctorId);

        return View(new PrescriptionDetailsViewModel
        {
            Prescription = prescription,
            Patient = await patientService.GetPatientDetailsAsync(prescription.PatientId),
            DoctorName = doctor?.FullName ?? prescription.DoctorName,
            Specialization = doctor?.SpecializationName ?? string.Empty,
            Branch = doctor is null ? string.Empty : $"{L[doctor.BranchName]}, {L[doctor.BranchCity]}"
        });
    }

    private static bool IsBlank(PrescriptionItemInput item) =>
        string.IsNullOrWhiteSpace(item.MedicationName) && string.IsNullOrWhiteSpace(item.Dosage)
        && string.IsNullOrWhiteSpace(item.Frequency) && string.IsNullOrWhiteSpace(item.Duration);
}
