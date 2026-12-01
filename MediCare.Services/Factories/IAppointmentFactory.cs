using MediCare.Data.Models.Entities;
using MediCare.Services.DTOs.Appointment;

namespace MediCare.Services.Factories;

/// <summary>
/// Builds a new Appointment entity with the right defaults for its type (InClinic / Video / FollowUp).
/// Pure object creation only: no database access and no validation (the service validates first).
/// </summary>
public interface IAppointmentFactory
{
    Appointment Create(CreateAppointmentDto dto, int patientId, Doctor doctor, DateTime date, TimeSpan endTime);
}
