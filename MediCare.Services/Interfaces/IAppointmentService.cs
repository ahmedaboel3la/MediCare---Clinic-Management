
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

    // Booking
    Task<bool> CreateAppointmentAsync( int patientId,CreateAppointmentDto dto);

    // Rescheduling
    Task<bool> RescheduleAppointmentAsync(int appointmentId,RescheduleAppointmentDto dto);

    // Cancellation
    Task<bool> CancelAppointmentAsync(int appointmentId);

    // Confirm / Reject / Complete
    Task<bool> UpdateAppointmentStatusAsync( int appointmentId,UpdateAppointmentStatusDto dto);
}
