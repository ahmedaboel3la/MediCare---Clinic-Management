using MediCare.Data.DbContexts;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

public class DoctorRepository : GenericRepository<Doctor>, IDoctorRepository
{
    public DoctorRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<Doctor> WithDetails()
        => Context.Doctors
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .Include(d => d.Branch);

    public async Task<Doctor?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
        => await WithDetails().FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<Doctor?> GetByUserIdAsync(string userId, CancellationToken ct = default)
        => await WithDetails().FirstOrDefaultAsync(d => d.UserId == userId, ct);

    public async Task<Doctor?> GetWithSchedulesAndVacationsAsync(int id, CancellationToken ct = default)
        => await Context.Doctors
            .Include(d => d.User)
            .Include(d => d.Schedules)
            .Include(d => d.Vacations)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<PagedResult<Doctor>> SearchAsync(
        string? searchTerm,
        int? specializationId,
        int? branchId,
        decimal? minFee,
        decimal? maxFee,
        int? minYearsOfExperience,
        bool approvedOnly = true,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        var query = WithDetails().AsNoTracking();

        if (approvedOnly)
            query = query.Where(d => d.ApprovalStatus == ApprovalStatus.Approved && d.User.IsActive);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(d =>
                d.User.FullName.Contains(term) ||
                d.Specialization.Name.Contains(term) ||
                d.Branch.City.Contains(term));
        }

        if (specializationId.HasValue)
            query = query.Where(d => d.SpecializationId == specializationId.Value);

        if (branchId.HasValue)
            query = query.Where(d => d.BranchId == branchId.Value);

        if (minFee.HasValue)
            query = query.Where(d => d.ConsultationFee >= minFee.Value);

        if (maxFee.HasValue)
            query = query.Where(d => d.ConsultationFee <= maxFee.Value);

        if (minYearsOfExperience.HasValue)
            query = query.Where(d => d.YearsOfExperience >= minYearsOfExperience.Value);

        return await query
            .OrderBy(d => d.User.FullName)
            .ToPagedResultAsync(pageNumber, pageSize, ct);
    }

    public async Task<IReadOnlyList<Doctor>> GetPendingApprovalAsync(CancellationToken ct = default)
        => await WithDetails()
            .AsNoTracking()
            .Where(d => d.ApprovalStatus == ApprovalStatus.Pending)
            .OrderBy(d => d.SubmittedAt)
            .ToListAsync(ct);

    public async Task<bool> IsLicenseNumberTakenAsync(string licenseNumber, int? excludeDoctorId = null, CancellationToken ct = default)
        => await Context.Doctors.AnyAsync(d =>
            d.LicenseNumber == licenseNumber &&
            (excludeDoctorId == null || d.Id != excludeDoctorId), ct);

    public async Task<bool> IsOnVacationAsync(int doctorId, DateTime date, CancellationToken ct = default)
    {
        var day = date.Date;
        return await Context.DoctorVacations.AnyAsync(v =>
            v.DoctorId == doctorId &&
            v.StartDate.Date <= day &&
            v.EndDate.Date >= day, ct);
    }
}
