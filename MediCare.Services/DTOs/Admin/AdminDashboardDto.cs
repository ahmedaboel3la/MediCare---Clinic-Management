namespace MediCare.Services.DTOs.Admin;

public sealed class AdminDashboardDto
{
    public int TotalDoctors { get; set; }
    public int PendingDoctors { get; set; }
    public int TotalPatients { get; set; }
    public int TotalAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
}
