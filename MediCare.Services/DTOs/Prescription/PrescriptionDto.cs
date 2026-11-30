namespace MediCare.Services.DTOs.Prescription;

public class PrescriptionDto
{
    public int Id { get; set; }

    public string PrescriptionNumber { get; set; } = string.Empty;

    public string PatientName { get; set; } = string.Empty;

    public string DoctorName { get; set; } = string.Empty;

    public DateTime IssuedDate { get; set; }

    public string Diagnosis { get; set; } = string.Empty;
}