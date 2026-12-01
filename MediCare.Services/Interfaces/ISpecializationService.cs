
using MediCare.Services.DTOs.Specialization;

namespace MediCare.Services.Interfaces;

public interface ISpecializationService
{
    Task<SpecializationDto?> GetSpecializationByIdAsync(int id);

    Task<IEnumerable<SpecializationDto>> GetAllSpecializationsAsync();

    Task<bool> CreateSpecializationAsync(CreateSpecializationDto dto);

    Task<bool> UpdateSpecializationAsync(int id, UpdateSpecializationDto dto);

    Task<bool> DeactivateSpecializationAsync(int id);
}
