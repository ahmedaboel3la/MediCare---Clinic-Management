using MediCare.Services.DTOs.PrescriptionItem;

namespace MediCare.Services.DTOs.Prescription;

public class PrescriptionDetailsDto
{
    public int Id { get; set; }

    public string PrescriptionNumber { get; set; } = string.Empty;

    public int MedicalRecordId { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public DateTime IssuedDate { get; set; }

    public string Diagnosis { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public ICollection<PrescriptionItemDto> Items { get; set; }
        = new List<PrescriptionItemDto>();
}