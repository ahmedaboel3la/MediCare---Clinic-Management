using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Prescription;

public class UpdatePrescriptionDto
{
    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }
}