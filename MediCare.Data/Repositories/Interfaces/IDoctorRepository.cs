using MediCare.Data.Models.Entities;

namespace MediCare.Data.Repositories.Interfaces;

public interface IDoctorRepository : IGenericRepository<Doctor>
{
    // Doctor + User + Specialization + Branch
    Task<Doctor?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<Doctor?> GetByUserIdAsync(string userId, CancellationToken ct = default);

    // Used to generate free slots for booking
    Task<Doctor?> GetWithSchedulesAndVacationsAsync(int id, CancellationToken ct = default);

    // Search & filter (patients see approved + active doctors only by default)
    Task<PagedResult<Doctor>> SearchAsync(
    string? searchTerm,
    int? specializationId,
    int? branchId,
    decimal? minFee,
    decimal? maxFee,
    int? minYearsOfExperience,
    DateTime? availableDate = null,
    TimeSpan? availableTime = null,
    bool approvedOnly = true,
    int pageNumber = 1,
    int pageSize = 10,
    CancellationToken ct = default);

    // Admin approval queue
    Task<IReadOnlyList<Doctor>> GetPendingApprovalAsync(CancellationToken ct = default);

    Task<bool> IsLicenseNumberTakenAsync(string licenseNumber, int? excludeDoctorId = null, CancellationToken ct = default);

    Task<bool> IsOnVacationAsync(int doctorId, DateTime date, CancellationToken ct = default);
}
