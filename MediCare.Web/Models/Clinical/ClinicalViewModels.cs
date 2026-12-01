using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.MedicalRecord;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.DTOs.Prescription;
using MediCare.Web.Services;

namespace MediCare.Web.Models.Clinical;

// T25 – doctor's patients, medical records and prescriptions.

public class DoctorPatientsViewModel
{
    public string? Search { get; set; }
    public IReadOnlyList<DoctorPatientRow> Patients { get; set; } = [];
}

public class PatientFileViewModel
{
    public PatientDetailsDto Patient { get; set; } = null!;
    public IReadOnlyList<DoctorRecordRow> Records { get; set; } = [];
    public IReadOnlyList<DoctorAppointmentRow> Appointments { get; set; } = [];
    public DateTime Now { get; set; }
}

public class MedicalRecordsIndexViewModel
{
    public string? Search { get; set; }
    public IReadOnlyList<DoctorRecordRow> Records { get; set; } = [];
}

public class MedicalRecordFormViewModel
{
    public int PatientId { get; set; }
    public int? AppointmentId { get; set; }

    [Required, MaxLength(2000)]
    public string Symptoms { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(2000), Display(Name = "Treatment notes")]
    public string? TreatmentNotes { get; set; }

    // Lab results, scans, photos… uploaded with the record (optional).
    [Display(Name = "Attachments")]
    public List<IFormFile> Files { get; set; } = [];

    [Display(Name = "Attachment type")]
    public DocumentType DocumentType { get; set; } = DocumentType.Other;

    // Display only (not posted back)
    [ValidateNever] public PatientDetailsDto? Patient { get; set; }
    [ValidateNever] public string? AppointmentLabel { get; set; }
}

public class MedicalRecordDetailsViewModel
{
    public MedicalRecordDetailsDto Record { get; set; } = null!;
    public PatientDetailsDto? Patient { get; set; }
    public IReadOnlyList<RecordPrescriptionRow> Prescriptions { get; set; } = [];
}

public class PrescriptionFormViewModel
{
    public int MedicalRecordId { get; set; }

    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public List<PrescriptionItemInput> Items { get; set; } = [new()];

    // Display only
    [ValidateNever] public PatientDetailsDto? Patient { get; set; }
    [ValidateNever] public DateTime? VisitDate { get; set; }
}

public class PrescriptionItemInput
{
    [Required(ErrorMessage = "Medication is required."), MaxLength(150), Display(Name = "Medication")]
    public string MedicationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Dosage is required."), MaxLength(50)]
    public string Dosage { get; set; } = string.Empty;

    [Required(ErrorMessage = "Frequency is required."), MaxLength(100)]
    public string Frequency { get; set; } = string.Empty;

    [Required(ErrorMessage = "Duration is required."), MaxLength(50)]
    public string Duration { get; set; } = string.Empty;
}

public class PrescriptionDetailsViewModel
{
    public PrescriptionDetailsDto Prescription { get; set; } = null!;
    public PatientDetailsDto? Patient { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
}

public class PrescriptionsIndexViewModel
{
    public string? Search { get; set; }
    public IReadOnlyList<PrescriptionDto> Prescriptions { get; set; } = [];
}
