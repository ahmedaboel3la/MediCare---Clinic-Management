namespace MediCare.Services.DTOs.Admin;

public sealed class SpecializationStatisticsDto
{
    public int SpecializationId { get; set; }
    public string SpecializationName { get; set; } = string.Empty;
    public int DoctorsCount { get; set; }
    public int AppointmentsCount { get; set; }
}
