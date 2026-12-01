using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.Common;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.DTOs.Notification;
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations;

/// <summary>
/// T22 – Decorator around AppointmentService (T15).
/// It passes every call to the real service unchanged, and when a write succeeds it sends the
/// matching real-time notification (T18):
///
///   Book                     → doctor:  "New booking request"
///   Reschedule (by patient)  → doctor:  "New booking request" (the new time needs approval again)
///   Confirm                  → patient: "Appointment confirmed"
///   Reject                   → patient: "Appointment not accepted" (+ reason)
///   Cancel                   → the other side: patient cancelled → doctor, doctor/admin cancelled → patient
///
/// AppointmentService itself knows nothing about notifications, and a failed notification
/// never undoes or fails the appointment change (it is already committed).
/// </summary>
public class NotifyingAppointmentService(
    AppointmentService inner,
    IUnitOfWork unitOfWork,
    INotificationService notifications,
    ICurrentUser currentUser,
    ILogger<NotifyingAppointmentService> logger) : IAppointmentService
{
    // ---------- Reads: passed through as they are ----------

    public Task<AppointmentDetailsDto?> GetAppointmentByIdAsync(int id)
        => inner.GetAppointmentByIdAsync(id);

    public Task<IEnumerable<AppointmentDto>> GetPatientAppointmentsAsync(int patientId)
        => inner.GetPatientAppointmentsAsync(patientId);

    public Task<IEnumerable<AppointmentDto>> GetDoctorAppointmentsAsync(int doctorId)
        => inner.GetDoctorAppointmentsAsync(doctorId);

    public Task<IEnumerable<AppointmentDto>> SearchAppointmentsAsync(AppointmentSearchDto searchDto)
        => inner.SearchAppointmentsAsync(searchDto);

    // ---------- Writes: real work first, then notify ----------

    public async Task<ServiceResult<int>> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto)
    {
        var result = await inner.CreateAppointmentAsync(patientId, dto);
        if (result.Succeeded)
            await NotifySafelyAsync(result.Data, NotificationType.AppointmentBooked);
        return result;
    }

    public async Task<ServiceResult> RescheduleAppointmentAsync(int appointmentId, RescheduleAppointmentDto dto)
    {
        var result = await inner.RescheduleAppointmentAsync(appointmentId, dto);
        if (result.Succeeded)
        {
            // The appointment is Pending again, so the doctor has to approve the new time.
            // If the doctor moved it themselves, there is nothing to ask them.
            await NotifySafelyAsync(appointmentId, NotificationType.AppointmentBooked,
                skipIf: a => a.Doctor.UserId == currentUser.UserId);
        }
        return result;
    }

    public async Task<ServiceResult> CancelAppointmentAsync(int appointmentId)
    {
        var result = await inner.CancelAppointmentAsync(appointmentId);
        if (result.Succeeded)
            await NotifyCancelledAsync(appointmentId);
        return result;
    }

    public async Task<ServiceResult> UpdateAppointmentStatusAsync(int appointmentId, UpdateAppointmentStatusDto dto)
    {
        var result = await inner.UpdateAppointmentStatusAsync(appointmentId, dto);
        if (!result.Succeeded)
            return result;

        switch (dto.Status)
        {
            case AppointmentStatus.Confirmed:
                await NotifySafelyAsync(appointmentId, NotificationType.AppointmentConfirmed);
                break;
            case AppointmentStatus.Rejected:
                await NotifySafelyAsync(appointmentId, NotificationType.AppointmentRejected);
                break;
            case AppointmentStatus.Cancelled:   // AppointmentService routes this to CancelAppointmentAsync
                await NotifyCancelledAsync(appointmentId);
                break;
            // Completed: nothing to tell anyone.
        }
        return result;
    }

    // ---------- Helpers ----------

    private Task NotifyCancelledAsync(int appointmentId)
        => NotifySafelyAsync(appointmentId, NotificationType.AppointmentCancelled,
            // The service doesn't say who cancelled, so we compare with the signed-in user:
            // anyone who isn't this appointment's doctor (the patient) → the doctor is told.
            // The doctor or an admin cancelled → the patient is told.
            cancelledByPatient: a => a.Doctor.UserId != currentUser.UserId
                                     && a.Patient.UserId == currentUser.UserId);

    private async Task NotifySafelyAsync(
        int appointmentId,
        NotificationType type,
        Func<Appointment, bool>? skipIf = null,
        Func<Appointment, bool>? cancelledByPatient = null)
    {
        try
        {
            // Patient.User + Doctor.User are included, so names and user ids are available.
            var appointment = await unitOfWork.Appointments.GetByIdWithDetailsAsync(appointmentId);
            if (appointment is null)
            {
                logger.LogWarning("Appointment {AppointmentId} not found for {Type} notification.", appointmentId, type);
                return;
            }

            if (skipIf?.Invoke(appointment) == true)
                return;

            await notifications.NotifyAsync(type, new AppointmentNotificationData
            {
                AppointmentId = appointment.Id,
                PatientUserId = appointment.Patient.UserId,
                PatientName = appointment.Patient.User.FullName,
                DoctorUserId = appointment.Doctor.UserId,
                DoctorName = appointment.Doctor.User.FullName,
                AppointmentDate = appointment.AppointmentDate,
                StartTime = appointment.StartTime,
                AppointmentType = appointment.Type,
                RejectionReason = appointment.RejectionReason,
                CancelledByPatient = cancelledByPatient?.Invoke(appointment) ?? false
            });
        }
        catch (Exception ex)
        {
            // The appointment change is already saved; a notification problem must not turn it into an error.
            logger.LogError(ex, "Could not send {Type} notification for appointment {AppointmentId}.", type, appointmentId);
        }
    }
}
