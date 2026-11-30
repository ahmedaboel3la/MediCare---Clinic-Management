using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctor;

public class CreateDoctorDto
{
    [Required]
    public int SpecializationId { get; set; }

    [Required]
    public int BranchId { get; set; }

    [Required, MaxLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal ConsultationFee { get; set; }

    [Range(0, 70)]
    public int YearsOfExperience { get; set; }

    [MaxLength(1000)]
    public string? Bio { get; set; }
}