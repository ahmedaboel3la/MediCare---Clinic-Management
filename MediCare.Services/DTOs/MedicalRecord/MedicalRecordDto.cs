namespace MediCare.Services.DTOs.MedicalRecord;

public class MedicalRecordDto
{
    public int Id { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public string DoctorName { get; set; } = string.Empty;

    public DateTime VisitDate { get; set; }

    public string Diagnosis { get; set; } = string.Empty;
}