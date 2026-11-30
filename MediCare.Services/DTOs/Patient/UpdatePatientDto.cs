
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Patient;

public class UpdatePatientDto
{
    [Required]
    public DateTime DateOfBirth { get; set; }

    [Required]
    public Gender Gender { get; set; }

    [MaxLength(5)]
    public string? BloodType { get; set; }

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(200)]
    public string? EmergencyContact { get; set; }

    [MaxLength(2000)]
    public string? MedicalHistorySummary { get; set; }
}
