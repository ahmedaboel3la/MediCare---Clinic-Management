using MediCare.Services.DTOs.PrescriptionItem;
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Prescription;

public class CreatePrescriptionDto
{
    [Required]
    public int MedicalRecordId { get; set; }

    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [Required]
    public ICollection<CreatePrescriptionItemDto> Items { get; set; }
        = new List<CreatePrescriptionItemDto>();
}