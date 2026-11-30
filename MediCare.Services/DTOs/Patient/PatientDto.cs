
namespace MediCare.Services.DTOs.Patient;

public class PatientDto
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }

    public DateTime DateOfBirth { get; set; }

    public int Age { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string? BloodType { get; set; }

    public string? Address { get; set; }
}
