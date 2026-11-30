
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Patient;

public class PatientSearchDto
{
    public string? SearchTerm { get; set; }

    public Gender? Gender { get; set; }

    public string? BloodType { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}
