using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctor;

public class CreateDoctorVacationDto
{
    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [MaxLength(200)]
    public string? Reason { get; set; }
}