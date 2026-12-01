namespace MediCare.Services.DTOs.Admin;

public sealed class RevenueReportDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Revenue { get; set; }
    public int PaidAppointmentsCount { get; set; }
}
