
using Microsoft.EntityFrameworkCore;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Services;

public class PatientService : IPatientService
{
    private readonly IUnitOfWork _unitOfWork;

    public PatientService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Get patient by ID
    public async Task<PatientDto?> GetPatientByIdAsync(int id)
    {
        var patient = await _unitOfWork.Patients.GetByIdWithDetailsAsync(id);

        return patient == null ? null : MapToDto(patient);
    }

    // Get patient details
    public async Task<PatientDetailsDto?> GetPatientDetailsAsync(int id)
    {
        var patient = await _unitOfWork.Patients.GetByIdWithDetailsAsync(id);

        if (patient == null)
            return null;

        var allergies = await _unitOfWork.Patients.GetAllergiesAsync(id);

        return new PatientDetailsDto
        {
            Id = patient.Id,
            FullName = patient.User.FullName,
            Email = patient.User.Email ?? string.Empty,
            PhoneNumber = patient.User.PhoneNumber,
            ProfileImagePath = patient.User.ProfileImagePath,
            DateOfBirth = patient.DateOfBirth,
            Age = patient.Age,
            Gender = patient.Gender.ToString(),
            BloodType = patient.BloodType,
            Address = patient.Address,
            EmergencyContact = patient.EmergencyContact,
            MedicalHistorySummary = patient.MedicalHistorySummary,
            Allergies = allergies.Select(MapAllergy).ToList()
        };
    }

    // Get all patients
    public async Task<IEnumerable<PatientDto>> GetAllPatientsAsync()
    {
        var result = await _unitOfWork.Patients.SearchAsync(
            searchTerm: null,
            gender: null,
            bloodType: null,
            pageNumber: 1,
            pageSize: 100);

        return result.Items.Select(MapToDto);
    }

    // Create patient
    public async Task<bool> CreatePatientAsync(string userId, CreatePatientDto dto)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        var existingPatient = await _unitOfWork.Patients.GetByUserIdAsync(userId);

        if (existingPatient != null)
            return false;

        var patient = new Patient
        {
            UserId = userId,
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            BloodType = dto.BloodType,
            Address = dto.Address,
            EmergencyContact = dto.EmergencyContact,
            MedicalHistorySummary = dto.MedicalHistorySummary
        };

        await _unitOfWork.Patients.AddAsync(patient);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Update patient
    public async Task<bool> UpdatePatientAsync(int id, UpdatePatientDto dto)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(id);

        if (patient == null)
            return false;

        patient.DateOfBirth = dto.DateOfBirth;
        patient.Gender = dto.Gender;
        patient.BloodType = dto.BloodType;
        patient.Address = dto.Address;
        patient.EmergencyContact = dto.EmergencyContact;
        patient.MedicalHistorySummary = dto.MedicalHistorySummary;

        _unitOfWork.Patients.Update(patient);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Search patients
    public async Task<IEnumerable<PatientDto>> SearchPatientsAsync(PatientSearchDto searchDto)
    {
        var result = await _unitOfWork.Patients.SearchAsync(
            searchTerm: searchDto.SearchTerm,
            gender: searchDto.Gender,
            bloodType: searchDto.BloodType,
            pageNumber: searchDto.PageNumber,
            pageSize: searchDto.PageSize);

        return result.Items.Select(MapToDto);
    }

    // Get patient allergies
    public async Task<IEnumerable<PatientAllergyDto>> GetPatientAllergiesAsync(int patientId)
    {
        var allergies = await _unitOfWork.Patients.GetAllergiesAsync(patientId);

        return allergies.Select(MapAllergy);
    }

    // Add patient allergy
    public async Task<bool> AddPatientAllergyAsync(
        int patientId, CreatePatientAllergyDto dto)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(patientId);

        if (patient == null)
            return false;

        var allergy = new PatientAllergy
        {
            PatientId = patientId,
            Name = dto.Name,
            Kind = dto.Kind
        };

        await _unitOfWork.Repository<PatientAllergy>().AddAsync(allergy);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Update patient allergy
    public async Task<bool> UpdatePatientAllergyAsync(
        int allergyId, UpdatePatientAllergyDto dto)
    {
        var allergy = await _unitOfWork.Repository<PatientAllergy>()
            .GetByIdAsync(allergyId);

        if (allergy == null)
            return false;

        allergy.Name = dto.Name;
        allergy.Kind = dto.Kind;

        _unitOfWork.Repository<PatientAllergy>().Update(allergy);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Delete patient allergy
    public async Task<bool> DeletePatientAllergyAsync(int allergyId)
    {
        var allergy = await _unitOfWork.Repository<PatientAllergy>()
            .GetByIdAsync(allergyId);

        if (allergy == null)
            return false;

        _unitOfWork.Repository<PatientAllergy>().Remove(allergy);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Mapping
    private static PatientDto MapToDto(Patient patient)
    {
        return new PatientDto
        {
            Id = patient.Id,
            FullName = patient.User.FullName,
            ProfileImagePath = patient.User.ProfileImagePath,
            DateOfBirth = patient.DateOfBirth,
            Age = patient.Age,
            Gender = patient.Gender.ToString(),
            BloodType = patient.BloodType,
            Address = patient.Address
        };
    }

    private static PatientAllergyDto MapAllergy(PatientAllergy allergy)
    {
        return new PatientAllergyDto
        {
            Id = allergy.Id,
            Name = allergy.Name,
            Kind = allergy.Kind
        };
    }
}
