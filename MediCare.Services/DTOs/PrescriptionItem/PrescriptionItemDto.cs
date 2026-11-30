namespace MediCare.Services.DTOs.PrescriptionItem;

public class PrescriptionItemDto
{
    public int Id { get; set; }

    public string MedicationName { get; set; } = string.Empty;

    public string Dosage { get; set; } = string.Empty;

    public string Frequency { get; set; } = string.Empty;

    public string Duration { get; set; } = string.Empty;
}