using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Models.Entities;

public class MedicalRecord : BaseEntity
{
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    // Optional 1:1 with the appointment that produced this record
    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public DateTime VisitDate { get; set; }

    [Required, MaxLength(2000)]
    public string Symptoms { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? TreatmentNotes { get; set; }

    public ICollection<MedicalDocument> Documents { get; set; } = new List<MedicalDocument>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}
