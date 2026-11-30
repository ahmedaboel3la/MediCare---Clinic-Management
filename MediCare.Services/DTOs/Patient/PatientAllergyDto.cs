
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Patient;

public class PatientAllergyDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public AllergyKind Kind { get; set; }
}
