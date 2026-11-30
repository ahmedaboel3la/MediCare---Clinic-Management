
namespace MediCare.Services.DTOs.Doctor;

public class DoctorDto
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }

    public string SpecializationName { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public string BranchCity { get; set; } = string.Empty;

    public decimal ConsultationFee { get; set; }

    public int YearsOfExperience { get; set; }

    public string? Bio { get; set; }
}
