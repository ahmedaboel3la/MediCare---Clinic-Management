
namespace MediCare.Services.DTOs.Patient;

public class PatientDetailsDto
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string? ProfileImagePath { get; set; }

    public DateTime DateOfBirth { get; set; }

    public int Age { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string? BloodType { get; set; }

    public string? Address { get; set; }

    public string? EmergencyContact { get; set; }

    public string? MedicalHistorySummary { get; set; }

    public ICollection<PatientAllergyDto> Allergies { get; set; }
        = new List<PatientAllergyDto>();
}
