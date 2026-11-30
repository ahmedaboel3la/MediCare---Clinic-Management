using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;

namespace MediCare.Data.Repositories.Interfaces;

public interface IPatientRepository : IGenericRepository<Patient>
{
    // Patient + User + Allergies
    Task<Patient?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<Patient?> GetByUserIdAsync(string userId, CancellationToken ct = default);

    Task<PagedResult<Patient>> SearchAsync(
        string? searchTerm,
        Gender? gender,
        string? bloodType,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken ct = default);

    // Used by the "allergic to this medicine" warning when writing a prescription
    Task<IReadOnlyList<PatientAllergy>> GetAllergiesAsync(int patientId, CancellationToken ct = default);
}
