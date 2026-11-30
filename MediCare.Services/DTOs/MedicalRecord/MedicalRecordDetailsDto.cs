using MediCare.Services.DTOs.MedicalDocument;

namespace MediCare.Services.DTOs.MedicalRecord;

public class MedicalRecordDetailsDto
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public int? AppointmentId { get; set; }

    public DateTime VisitDate { get; set; }

    public string Symptoms { get; set; } = string.Empty;

    public string Diagnosis { get; set; } = string.Empty;

    public string? TreatmentNotes { get; set; }

    public ICollection<MedicalDocumentDto> Documents { get; set; }
        = new List<MedicalDocumentDto>();
}