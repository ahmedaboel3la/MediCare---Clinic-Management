namespace MediCare.Services.DTOs.Doctor;

public class DoctorVacationDto
{
    public int Id { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public string? Reason { get; set; }
}