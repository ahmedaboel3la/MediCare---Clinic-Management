using MediCare.Data.DbContexts;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

public class AppointmentRepository : GenericRepository<Appointment>, IAppointmentRepository
{
    // Same statuses as the filtered unique index in AppointmentConfiguration: (0, 1, 4)
    private static readonly AppointmentStatus[] ActiveStatuses =
    {
        AppointmentStatus.Pending,
        AppointmentStatus.Confirmed,
        AppointmentStatus.Completed
    };

    public AppointmentRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<Appointment> WithDetails()
        => Context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialization);

    public async Task<Appointment?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
        => await WithDetails().FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Appointment>> GetByPatientAsync(int patientId, CancellationToken ct = default)
        => await WithDetails()
            .AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Appointment>> GetByDoctorAsync(int doctorId, CancellationToken ct = default)
        => await WithDetails()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Appointment>> GetConflictsAsync(
        int doctorId,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime,
        int? excludeAppointmentId = null,
        CancellationToken ct = default)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        var active = ActiveStatuses;

        // Two ranges overlap when: existing.Start < new.End AND existing.End > new.Start
        return await Context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd &&
                active.Contains(a.Status) &&
                a.StartTime < endTime && a.EndTime > startTime &&
                (excludeAppointmentId == null || a.Id != excludeAppointmentId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Appointment>> GetPatientConflictsAsync(
        int patientId,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime,
        int? excludeAppointmentId = null,
        CancellationToken ct = default)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        var active = ActiveStatuses;

        return await Context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.PatientId == patientId &&
                a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd &&
                active.Contains(a.Status) &&
                a.StartTime < endTime && a.EndTime > startTime &&
                (excludeAppointmentId == null || a.Id != excludeAppointmentId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Appointment>> GetActiveByDoctorAndDateAsync(int doctorId, DateTime date, CancellationToken ct = default)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        var active = ActiveStatuses;

        return await Context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd &&
                active.Contains(a.Status))
            .OrderBy(a => a.StartTime)
            .ToListAsync(ct);
    }

    public async Task<PagedResult<Appointment>> SearchAsync(
        int? doctorId,
        int? patientId,
        DateTime? fromDate,
        DateTime? toDate,
        AppointmentStatus? status,
        AppointmentType? type,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        var query = WithDetails().AsNoTracking();

        if (doctorId.HasValue)
            query = query.Where(a => a.DoctorId == doctorId.Value);

        if (patientId.HasValue)
            query = query.Where(a => a.PatientId == patientId.Value);

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(a => a.AppointmentDate >= from);
        }

        if (toDate.HasValue)
        {
            var toExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(a => a.AppointmentDate < toExclusive);
        }

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        if (type.HasValue)
            query = query.Where(a => a.Type == type.Value);

        return await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToPagedResultAsync(pageNumber, pageSize, ct);
    }
}
