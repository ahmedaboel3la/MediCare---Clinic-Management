
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Appointment;

public class AppointmentSearchDto
{
    public int? DoctorId { get; set; }

    public int? PatientId { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public AppointmentStatus? Status { get; set; }

    public AppointmentType? Type { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}
