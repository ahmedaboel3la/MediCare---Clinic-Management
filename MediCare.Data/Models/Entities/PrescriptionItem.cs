using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

public class PrescriptionItem : BaseEntity
{
    public int PrescriptionId { get; set; }
    public Prescription Prescription { get; set; } = null!;

    [Required, MaxLength(150)]
    public string MedicationName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Dosage { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Frequency { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Duration { get; set; } = string.Empty;
}
