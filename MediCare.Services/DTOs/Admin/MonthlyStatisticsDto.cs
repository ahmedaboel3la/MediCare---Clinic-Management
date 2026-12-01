namespace MediCare.Services.DTOs.Admin;

public sealed class MonthlyStatisticsDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int AppointmentsCount { get; set; }
    public int CompletedAppointments { get; set; }
    public decimal Revenue { get; set; }
}
