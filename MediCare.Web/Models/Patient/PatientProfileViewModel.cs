using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.DTOs.MedicalRecord;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.DTOs.Prescription;

namespace MediCare.Web.Models.Patient;

/// <summary>Patient profile (T19 design, T30 data).</summary>
public class PatientProfileViewModel
{
    public PatientDetailsDto Patient { get; init; } = new() { Allergies = [] };

    public string PatientCode => $"MC-{Patient.Id:D5}";

    public string Initials => string.Concat(
        Patient.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));

    public IReadOnlyList<AppointmentDto> Upcoming { get; init; } = [];
    public IReadOnlyList<AppointmentDto> Past { get; init; } = [];

    public IReadOnlyList<MedicalRecordDetailsDto> Records { get; init; } = [];

    public IReadOnlyList<PrescriptionDto> Prescriptions { get; init; } = [];
    public PrescriptionDetailsDto? SelectedPrescription { get; init; }

    public NotificationPreferencesForm Preferences { get; init; } = new();
    public PersonalInfoForm PersonalInfo { get; init; } = new();
}

/// <summary>"Personal Info" modal.</summary>
public class PersonalInfoForm
{
    [Required, StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateTime DateOfBirth { get; set; }

    [Required]
    public Gender Gender { get; set; }

    [StringLength(5)]
    [Display(Name = "Blood type")]
    public string? BloodType { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(200)]
    [Display(Name = "Emergency contact")]
    public string? EmergencyContact { get; set; }

    [StringLength(2000)]
    [Display(Name = "Medical history")]
    public string? MedicalHistorySummary { get; set; }
}

/// <summary>"Notification preferences" card (stored in NotificationPreferences).</summary>
public class NotificationPreferencesForm
{
    public bool SmsEnabled { get; set; } = true;
    public bool EmailEnabled { get; set; } = true;
    public bool InAppEnabled { get; set; } = true;
    public ReminderTiming ReminderTiming { get; set; } = ReminderTiming.Hours24;
}
