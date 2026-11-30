using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.PrescriptionItem;

public class CreatePrescriptionItemDto
{
    [Required, MaxLength(150)]
    public string MedicationName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Dosage { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Frequency { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Duration { get; set; } = string.Empty;
}