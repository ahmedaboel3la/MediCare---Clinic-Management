namespace MediCare.Services.DTOs.Admin;

public sealed class DoctorStatisticsDto
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int AppointmentsCount { get; set; }
    public decimal Revenue { get; set; }
}
