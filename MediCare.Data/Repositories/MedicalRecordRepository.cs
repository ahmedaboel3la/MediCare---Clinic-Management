using MediCare.Data.DbContexts;
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

public class MedicalRecordRepository : GenericRepository<MedicalRecord>, IMedicalRecordRepository
{
    public MedicalRecordRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<MedicalRecord> WithParticipants()
        => Context.MedicalRecords
            .Include(m => m.Patient).ThenInclude(p => p.User)
            .Include(m => m.Doctor).ThenInclude(d => d.User);

    public async Task<MedicalRecord?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
        => await WithParticipants()
            .Include(m => m.Documents)
            .FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<MedicalRecord?> GetByAppointmentIdAsync(int appointmentId, CancellationToken ct = default)
        => await Context.MedicalRecords
            .FirstOrDefaultAsync(m => m.AppointmentId == appointmentId, ct);

    public async Task<IReadOnlyList<MedicalRecord>> GetByPatientAsync(int patientId, CancellationToken ct = default)
        => await WithParticipants()
            .AsNoTracking()
            .Where(m => m.PatientId == patientId)
            .OrderByDescending(m => m.VisitDate)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<MedicalRecord>> GetByDoctorAsync(int doctorId, CancellationToken ct = default)
        => await WithParticipants()
            .AsNoTracking()
            .Where(m => m.DoctorId == doctorId)
            .OrderByDescending(m => m.VisitDate)
            .ToListAsync(ct);
}
