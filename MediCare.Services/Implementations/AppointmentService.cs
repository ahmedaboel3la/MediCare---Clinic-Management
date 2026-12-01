using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.Common;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.Factories;
using MediCare.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public class AppointmentService : IAppointmentService
{
    // A follow-up must come within this many days of a completed visit with the same doctor (assumption).
    private const int FollowUpWindowDays = 30;

    private const string AppointmentNotFound = "Appointment not found.";
    private const string SlotTakenMessage = "This time slot was just booked by someone else. Please choose another one.";

    private static readonly TimeZoneInfo ClinicTimeZone = ResolveClinicTimeZone();

    private readonly IUnitOfWork _uow;
    private readonly IAppointmentFactory _factory;
    private readonly TimeProvider _clock;

    // timeProvider is optional: if it isn't registered in DI, the real clock is used (a fake one can be passed in tests).
    public AppointmentService(IUnitOfWork uow, IAppointmentFactory factory, TimeProvider? timeProvider = null)
    {
        _uow = uow;
        _factory = factory;
        _clock = timeProvider ?? TimeProvider.System;
    }

  
    // Reads
    
    public async Task<AppointmentDetailsDto?> GetAppointmentByIdAsync(int id)
    {
        var appointment = await _uow.Appointments.GetByIdWithDetailsAsync(id);
        return appointment is null ? null : ToDetailsDto(appointment);
    }

    public async Task<IEnumerable<AppointmentDto>> GetPatientAppointmentsAsync(int patientId)
    {
        var appointments = await _uow.Appointments.GetByPatientAsync(patientId);
        return appointments.Select(ToDto).ToList();
    }

    public async Task<IEnumerable<AppointmentDto>> GetDoctorAppointmentsAsync(int doctorId)
    {
        var appointments = await _uow.Appointments.GetByDoctorAsync(doctorId);
        return appointments.Select(ToDto).ToList();
    }

    public async Task<IEnumerable<AppointmentDto>> SearchAppointmentsAsync(AppointmentSearchDto searchDto)
    {
        var page = await _uow.Appointments.SearchAsync(
            searchDto.DoctorId,
            searchDto.PatientId,
            searchDto.FromDate,
            searchDto.ToDate,
            searchDto.Status,
            searchDto.Type,
            searchDto.PageNumber,
            searchDto.PageSize);

        return page.Items.Select(ToDto).ToList();
    }


    // Booking
   
    public async Task<ServiceResult<int>> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto)
    {
        Appointment? created = null;

        var error = await InTransactionAsync(async () =>
        {
            var patient = await _uow.Patients.GetByIdAsync(patientId);
            if (patient is null)
                return "Patient not found.";

            var doctor = await _uow.Doctors.GetWithSchedulesAndVacationsAsync(dto.DoctorId);
            if (doctor is null || doctor.ApprovalStatus != ApprovalStatus.Approved || !doctor.User.IsActive)
                return "This doctor is not available for booking.";

            var date = dto.AppointmentDate.Date;

            // Working hours + vacation + past + double booking (doctor and patient)
            var slot = await CheckSlotAsync(doctor, patientId, date, dto.StartTime, excludeAppointmentId: null);
            if (slot.Error is not null)
                return slot.Error;

            if (dto.Type == AppointmentType.FollowUp &&
                !await HasRecentCompletedVisitAsync(patientId, doctor.Id, date))
                return $"A follow-up needs a completed visit with this doctor in the last {FollowUpWindowDays} days.";

            created = _factory.Create(dto, patientId, doctor, date, slot.EndTime);
            await _uow.Appointments.AddAsync(created);
            return null;
        });

        return error is null
            ? ServiceResult<int>.Ok(created!.Id)   // Id is filled in when the transaction commits
            : ServiceResult<int>.Fail(error);
    }


    // Rescheduling

    public async Task<ServiceResult> RescheduleAppointmentAsync(int appointmentId, RescheduleAppointmentDto dto)
    {
        var error = await InTransactionAsync(async () =>
        {
            var appointment = await _uow.Appointments.GetByIdAsync(appointmentId);
            if (appointment is null)
                return AppointmentNotFound;

            if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
                return $"A {appointment.Status} appointment can't be rescheduled.";

            if (StartOf(appointment) <= ClinicNow())
                return "Past appointments can't be rescheduled.";

            var newDate = dto.AppointmentDate.Date;
            if (newDate == appointment.AppointmentDate.Date && dto.StartTime == appointment.StartTime)
                return "The new time is the same as the current one.";

            var doctor = await _uow.Doctors.GetWithSchedulesAndVacationsAsync(appointment.DoctorId);
            if (doctor is null)
                return "Doctor not found.";

            // excludeAppointmentId: the appointment must not conflict with itself
            var slot = await CheckSlotAsync(doctor, appointment.PatientId, newDate, dto.StartTime, appointment.Id);
            if (slot.Error is not null)
                return slot.Error;

            appointment.AppointmentDate = newDate;
            appointment.StartTime = dto.StartTime;
            appointment.EndTime = slot.EndTime;

            // A new time needs the doctor's approval again (assumption: the old confirmation was for the old time)
            appointment.Status = AppointmentStatus.Pending;
            return null;
        });

        return error is null ? ServiceResult.Ok() : ServiceResult.Fail(error);
    }

 
    // Cancellation
 
    public async Task<ServiceResult> CancelAppointmentAsync(int appointmentId)
    {
        var error = await InTransactionAsync(async () =>
        {
            var appointment = await _uow.Appointments.GetByIdAsync(appointmentId);
            if (appointment is null)
                return AppointmentNotFound;

            if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
                return $"A {appointment.Status} appointment can't be cancelled.";

            if (StartOf(appointment) <= ClinicNow())
                return "Past appointments can't be cancelled.";

            // Cancelled is outside the unique index filter, so the slot becomes free again
            appointment.Status = AppointmentStatus.Cancelled;
            return null;
        });

        return error is null ? ServiceResult.Ok() : ServiceResult.Fail(error);
    }


    // Confirm / Reject / Complete
    // Allowed: Pending -> Confirmed | Rejected, Confirmed -> Completed. Cancelled goes through CancelAppointmentAsync.
   
    public async Task<ServiceResult> UpdateAppointmentStatusAsync(int appointmentId, UpdateAppointmentStatusDto dto)
    {
        if (dto.Status == AppointmentStatus.Cancelled)
            return await CancelAppointmentAsync(appointmentId);

        var error = await InTransactionAsync(async () =>
        {
            var appointment = await _uow.Appointments.GetByIdAsync(appointmentId);
            if (appointment is null)
                return AppointmentNotFound;

            var now = ClinicNow();

            switch (dto.Status)
            {
                case AppointmentStatus.Confirmed:
                    if (appointment.Status != AppointmentStatus.Pending)
                        return "Only pending appointments can be confirmed.";
                    if (StartOf(appointment) <= now)
                        return "This appointment time has already passed.";

                    appointment.Status = AppointmentStatus.Confirmed;
                    appointment.RejectionReason = null;
                    break;

                case AppointmentStatus.Rejected:
                    if (appointment.Status != AppointmentStatus.Pending)
                        return "Only pending appointments can be rejected.";

                    appointment.Status = AppointmentStatus.Rejected;
                    appointment.RejectionReason = string.IsNullOrWhiteSpace(dto.RejectionReason)
                        ? null
                        : dto.RejectionReason.Trim();
                    break;

                case AppointmentStatus.Completed:
                    if (appointment.Status != AppointmentStatus.Confirmed)
                        return "Only confirmed appointments can be completed.";
                    if (StartOf(appointment) > now)
                        return "An appointment can't be completed before it starts.";

                    appointment.Status = AppointmentStatus.Completed;
                    break;

                default:
                    return "This status change is not supported.";
            }

            return null;
        });

        return error is null ? ServiceResult.Ok() : ServiceResult.Fail(error);
    }

   
    // Conflict detection / working-hours validation
   

    /// <summary>
    /// Checks that the doctor can see a patient at this date/time.
    /// Returns an Error message when not, otherwise the computed EndTime of the slot.
    /// </summary>
    private async Task<(string? Error, TimeSpan EndTime)> CheckSlotAsync(
        Doctor doctor, int patientId, DateTime date, TimeSpan startTime, int? excludeAppointmentId)
    {
        if (startTime < TimeSpan.Zero || startTime >= TimeSpan.FromDays(1))
            return ("Invalid start time.", default);

        // 1) Not in the past (clinic local time)
        if (date + startTime <= ClinicNow())
            return ("You can't book a time in the past.", default);

        // 2) Doctor vacation
        if (doctor.Vacations.Any(v => v.StartDate.Date <= date && v.EndDate.Date >= date))
            return ("The doctor is on vacation on this date.", default);

        // 3) Working day
        var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
        if (schedule is null || schedule.IsDayOff)
            return ($"The doctor doesn't work on {date.DayOfWeek}.", default);

        // 4) Inside working hours
        var duration = TimeSpan.FromMinutes(schedule.SlotDurationMinutes);
        var endTime = startTime + duration;

        if (startTime < schedule.StartTime || endTime > schedule.EndTime)
            return ($"This time is outside the doctor's working hours ({schedule.StartTime:hh\\:mm} - {schedule.EndTime:hh\\:mm}).", default);

        // 5) Must start exactly on a slot boundary (e.g. 09:00, 09:30, 10:00 for 30-minute slots)
        if ((startTime - schedule.StartTime).Ticks % duration.Ticks != 0)
            return ("The start time doesn't match one of the doctor's available slots.", default);

        // 6) Double booking: doctor
        var doctorConflicts = await _uow.Appointments.GetConflictsAsync(
            doctor.Id, date, startTime, endTime, excludeAppointmentId);
        if (doctorConflicts.Count > 0)
            return ("This time slot is already booked.", default);

        // 7) Double booking: the patient can't be in two places at once
        var patientConflicts = await _uow.Appointments.GetPatientConflictsAsync(
            patientId, date, startTime, endTime, excludeAppointmentId);
        if (patientConflicts.Count > 0)
            return ("You already have another appointment at this time.", default);

        return (null, endTime);
    }

    private async Task<bool> HasRecentCompletedVisitAsync(int patientId, int doctorId, DateTime date)
    {
        var cutoff = date.AddDays(-FollowUpWindowDays);

        return await _uow.Appointments.AnyAsync(a =>
            a.PatientId == patientId &&
            a.DoctorId == doctorId &&
            a.Status == AppointmentStatus.Completed &&
            a.AppointmentDate >= cutoff &&
            a.AppointmentDate <= date);
    }

   
    // Transaction helper
    // work() returns null on success, or an error message (the transaction is then rolled back).
   
    private async Task<string?> InTransactionAsync(Func<Task<string?>> work)
    {
        await _uow.BeginTransactionAsync();

        try
        {
            var error = await work();
            if (error is not null)
            {
                await _uow.RollbackTransactionAsync();
                return error;
            }

            await _uow.CommitTransactionAsync();   // SaveChanges + Commit
            return null;
        }
        catch (DbUpdateException ex) when (IsUniqueIndexViolation(ex))
        {
            // Two people booked the same slot at the same moment; the DB unique index let only one through.
            // (CommitTransactionAsync has already rolled back.)
            return SlotTakenMessage;
        }
        catch
        {
            await _uow.RollbackTransactionAsync();   // no-op if the transaction is already closed
            throw;
        }
    }

    // SQL Server: 2601 = duplicate key in a unique index, 2627 = unique constraint violation
    private static bool IsUniqueIndexViolation(DbUpdateException ex)
        => ex.InnerException is SqlException { Number: 2601 or 2627 };

  
    // Time helpers (appointments are stored in clinic local time: Cairo)
    
    private DateTime ClinicNow()
        => TimeZoneInfo.ConvertTimeFromUtc(_clock.GetUtcNow().UtcDateTime, ClinicTimeZone);

    private static DateTime StartOf(Appointment appointment)
        => appointment.AppointmentDate.Date + appointment.StartTime;

    private static TimeZoneInfo ResolveClinicTimeZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.CreateCustomTimeZone("Cairo", TimeSpan.FromHours(2), "Cairo", "Cairo");
    }

    
    // Mapping
   
    private static AppointmentDto ToDto(Appointment a) => new()
    {
        Id = a.Id,
        PatientName = a.Patient.User.FullName,
        DoctorName = a.Doctor.User.FullName,
        SpecializationName = a.Doctor.Specialization.Name,
        AppointmentDate = a.AppointmentDate,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        Type = a.Type.ToString(),
        Status = a.Status.ToString(),
        Fee = a.Fee
    };

    private static AppointmentDetailsDto ToDetailsDto(Appointment a) => new()
    {
        Id = a.Id,
        PatientId = a.PatientId,
        PatientName = a.Patient.User.FullName,
        DoctorId = a.DoctorId,
        DoctorName = a.Doctor.User.FullName,
        SpecializationName = a.Doctor.Specialization.Name,
        AppointmentDate = a.AppointmentDate,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        Type = a.Type.ToString(),
        Status = a.Status.ToString(),
        ReasonForVisit = a.ReasonForVisit,
        Notes = a.Notes,
        RejectionReason = a.RejectionReason,
        Fee = a.Fee,
        RemindBySms = a.RemindBySms,
        RemindByEmail = a.RemindByEmail,
        CreatedAt = a.CreatedAt
    };
}
