
namespace MediCare.Services.DTOs.Doctor;

public class DoctorSlotDto
{
    public string Title { get; set; } = "Available";

    public DateTime Start { get; set; }

    public DateTime End { get; set; }

    public bool IsAvailable { get; set; } = true;
}
