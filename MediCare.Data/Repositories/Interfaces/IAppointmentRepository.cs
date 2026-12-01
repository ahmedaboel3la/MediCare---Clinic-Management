using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Repositories.Interfaces;

public interface IAppointmentRepository : IGenericRepository<Appointment>
{
    // Appointment + Patient.User + Doctor.User + Doctor.Specialization
    Task<Appointment?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Appointment>> GetByPatientAsync(int patientId, CancellationToken ct = default);

    Task<IReadOnlyList<Appointment>> GetByDoctorAsync(int doctorId, CancellationToken ct = default);

    /// <summary>
    /// Active appointments (Pending / Confirmed / Completed) of the doctor that overlap
    /// the given time range on the given date. Empty list = the slot is free.
    /// Pass excludeAppointmentId when rescheduling so the appointment doesn't conflict with itself.
    /// </summary>
    Task<IReadOnlyList<Appointment>> GetConflictsAsync(
        int doctorId,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime,
        int? excludeAppointmentId = null,
        CancellationToken ct = default);

    /// <summary>Same as GetConflictsAsync but for the patient (a patient can't be in two appointments at once).</summary>
    Task<IReadOnlyList<Appointment>> GetPatientConflictsAsync(
        int patientId,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime,
        int? excludeAppointmentId = null,
        CancellationToken ct = default);

    // All active appointments of a doctor on one day (to remove booked slots from the free list)
    Task<IReadOnlyList<Appointment>> GetActiveByDoctorAndDateAsync(int doctorId, DateTime date, CancellationToken ct = default);

    Task<PagedResult<Appointment>> SearchAsync(
        int? doctorId,
        int? patientId,
        DateTime? fromDate,
        DateTime? toDate,
        AppointmentStatus? status,
        AppointmentType? type,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken ct = default);
}
