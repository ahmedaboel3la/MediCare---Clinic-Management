using MediCare.Services.Common;
using MediCare.Services.DTOs.Appointment;

namespace MediCare.Services.Interfaces;

public interface IAppointmentService
{
    // Appointment Details
    Task<AppointmentDetailsDto?> GetAppointmentByIdAsync(int id);

    // Get Appointments
    Task<IEnumerable<AppointmentDto>> GetPatientAppointmentsAsync(int patientId);

    Task<IEnumerable<AppointmentDto>> GetDoctorAppointmentsAsync(int doctorId);

    // Search & Filter
    Task<IEnumerable<AppointmentDto>> SearchAppointmentsAsync(
        AppointmentSearchDto searchDto);

    // Booking: on success, Data = the new appointment Id. On failure, Error says why.
    Task<ServiceResult<int>> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto);

    // Rescheduling
    Task<ServiceResult> RescheduleAppointmentAsync(int appointmentId, RescheduleAppointmentDto dto);

    // Cancellation
    Task<ServiceResult> CancelAppointmentAsync(int appointmentId);

    // Confirm / Reject / Complete
    Task<ServiceResult> UpdateAppointmentStatusAsync(int appointmentId, UpdateAppointmentStatusDto dto);
}
