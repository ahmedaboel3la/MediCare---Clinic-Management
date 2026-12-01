
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Specialization;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Services;

public class SpecializationService : ISpecializationService
{
    private readonly IUnitOfWork _unitOfWork;

    public SpecializationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<SpecializationDto?> GetSpecializationByIdAsync(int id)
    {
        var specialization = await _unitOfWork
            .Repository<Specialization>()
            .GetByIdAsync(id);

        return specialization == null ? null : MapToDto(specialization);
    }

    public async Task<IEnumerable<SpecializationDto>> GetAllSpecializationsAsync()
    {
        var specializations = await _unitOfWork
            .Repository<Specialization>()
            .Query()
            .OrderBy(s => s.Name)
            .ToListAsync();

        return specializations.Select(MapToDto);
    }

    public async Task<bool> CreateSpecializationAsync(
        CreateSpecializationDto dto)
    {
        var repository = _unitOfWork.Repository<Specialization>();

        var name = dto.Name.Trim();

        var exists = await repository.AnyAsync(s => s.Name == name);

        if (exists)
            return false;

        var specialization = new Specialization
        {
            Name = name,
            Description = dto.Description?.Trim(),
            IsActive = true
        };

        await repository.AddAsync(specialization);

        return await _unitOfWork.SaveChangesAsync() > 0;
    }

    public async Task<bool> UpdateSpecializationAsync(
        int id,
        UpdateSpecializationDto dto)
    {
        var repository = _unitOfWork.Repository<Specialization>();

        var specialization = await repository.GetByIdAsync(id);

        if (specialization == null)
            return false;

        var name = dto.Name.Trim();

        var exists = await repository.AnyAsync(
            s => s.Name == name && s.Id != id);

        if (exists)
            return false;

        specialization.Name = name;
        specialization.Description = dto.Description?.Trim();
        specialization.IsActive = dto.IsActive;

        repository.Update(specialization);

        return await _unitOfWork.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeactivateSpecializationAsync(int id)
    {
        var repository = _unitOfWork.Repository<Specialization>();

        var specialization = await repository.GetByIdAsync(id);

        if (specialization == null)
            return false;

        specialization.IsActive = false;

        repository.Update(specialization);

        return await _unitOfWork.SaveChangesAsync() > 0;
    }

    private static SpecializationDto MapToDto(Specialization specialization)
    {
        return new SpecializationDto
        {
            Id = specialization.Id,
            Name = specialization.Name,
            Description = specialization.Description,
            IsActive = specialization.IsActive
        };
    }
}
