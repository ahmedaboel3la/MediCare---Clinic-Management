
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Patient;

public class UpdatePatientAllergyDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public AllergyKind Kind { get; set; }
}
