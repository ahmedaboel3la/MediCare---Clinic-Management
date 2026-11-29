using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

public class Prescription : BaseEntity
{
    // Example: RX-7741
    [Required, MaxLength(30)]
    public string PrescriptionNumber { get; set; } = string.Empty;

    public int MedicalRecordId { get; set; }
    public MedicalRecord MedicalRecord { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DateTime IssuedDate { get; set; } = DateTime.UtcNow;

    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
}
