using MediCare.Data.DbContexts;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

public class PatientRepository : GenericRepository<Patient>, IPatientRepository
{
    public PatientRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Patient?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
        => await Context.Patients
            .Include(p => p.User)
            .Include(p => p.Allergies)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Patient?> GetByUserIdAsync(string userId, CancellationToken ct = default)
        => await Context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task<PagedResult<Patient>> SearchAsync(
        string? searchTerm,
        Gender? gender,
        string? bloodType,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        var query = Context.Patients
            .AsNoTracking()
            .Include(p => p.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(p =>
                p.User.FullName.Contains(term) ||
                (p.User.Email != null && p.User.Email.Contains(term)) ||
                (p.User.PhoneNumber != null && p.User.PhoneNumber.Contains(term)));
        }

        if (gender.HasValue)
            query = query.Where(p => p.Gender == gender.Value);

        if (!string.IsNullOrWhiteSpace(bloodType))
        {
            var blood = bloodType.Trim();
            query = query.Where(p => p.BloodType == blood);
        }

        return await query
            .OrderBy(p => p.User.FullName)
            .ToPagedResultAsync(pageNumber, pageSize, ct);
    }

    public async Task<IReadOnlyList<PatientAllergy>> GetAllergiesAsync(int patientId, CancellationToken ct = default)
        => await Context.PatientAllergies
            .AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderBy(a => a.Name)
            .ToListAsync(ct);
}
