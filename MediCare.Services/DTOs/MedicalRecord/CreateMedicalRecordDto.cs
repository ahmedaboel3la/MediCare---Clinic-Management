using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.MedicalRecord;

public class CreateMedicalRecordDto
{
    public int? AppointmentId { get; set; }

    [Required, MaxLength(2000)]
    public string Symptoms { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? TreatmentNotes { get; set; }
}