using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Account;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public class AccountService(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager) : IAccountService
{
    public async Task<RegistrationResult> RegisterPatientAsync(RegisterUserDto user, CreatePatientDto patient)
    {
        if (patient.DateOfBirth.Date >= DateTime.Today || patient.DateOfBirth.Year < 1900)
            return RegistrationResult.Fail(nameof(patient.DateOfBirth), "Enter a valid date of birth.");

        return await CreateUserWithProfileAsync(user, Roles.Patient, newUser =>
            unitOfWork.Patients.AddAsync(new Patient
            {
                UserId = newUser.Id,
                DateOfBirth = patient.DateOfBirth.Date,
                Gender = patient.Gender,
                BloodType = patient.BloodType,
                Address = patient.Address,
                EmergencyContact = patient.EmergencyContact,
                MedicalHistorySummary = patient.MedicalHistorySummary
            }));
    }

    public async Task<RegistrationResult> RegisterDoctorAsync(RegisterUserDto user, CreateDoctorDto doctor, string? profileImagePath)
    {
        if (!await unitOfWork.Repository<Specialization>().AnyAsync(s => s.Id == doctor.SpecializationId && s.IsActive))
            return RegistrationResult.Fail(nameof(doctor.SpecializationId), "Choose a specialization from the list.");

        if (!await unitOfWork.Repository<Branch>().AnyAsync(b => b.Id == doctor.BranchId))
            return RegistrationResult.Fail(nameof(doctor.BranchId), "Choose a branch from the list.");

        var license = doctor.LicenseNumber.Trim();
        if (await unitOfWork.Doctors.IsLicenseNumberTakenAsync(license))
            return RegistrationResult.Fail(nameof(doctor.LicenseNumber), "This license number is already registered.");

        return await CreateUserWithProfileAsync(user, Roles.Doctor, newUser =>
        {
            newUser.ProfileImagePath = profileImagePath;
            return unitOfWork.Doctors.AddAsync(new Doctor
            {
                UserId = newUser.Id,
                SpecializationId = doctor.SpecializationId,
                BranchId = doctor.BranchId,
                LicenseNumber = license,
                ConsultationFee = doctor.ConsultationFee,
                YearsOfExperience = doctor.YearsOfExperience,
                Bio = doctor.Bio,
                ProfileImagePath = profileImagePath,
                ApprovalStatus = ApprovalStatus.Pending,   // admin approves later (T27)
                SubmittedAt = DateTime.UtcNow
            });
        });
    }

    public async Task<AccountAccess> GetAccessAsync(ApplicationUser user)
    {
        if (!user.IsActive)
            return AccountAccess.Deactivated;

        // Only doctors have an approval step; patients and admins have no Doctor row.
        var approval = await unitOfWork.Doctors.Query()
            .AsNoTracking()
            .Where(d => d.UserId == user.Id)
            .Select(d => (ApprovalStatus?)d.ApprovalStatus)
            .FirstOrDefaultAsync();

        return approval switch
        {
            ApprovalStatus.Pending => AccountAccess.PendingApproval,
            ApprovalStatus.Rejected => AccountAccess.Rejected,
            _ => AccountAccess.Allowed
        };
    }

    public async Task<RegistrationLookupsDto> GetRegistrationLookupsAsync() => new()
    {
        Specializations = await unitOfWork.Repository<Specialization>().Query()
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new LookupItemDto(s.Id, s.Name))
            .ToListAsync(),
        Branches = await unitOfWork.Repository<Branch>().Query()
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new LookupItemDto(b.Id, b.Name + " - " + b.City))
            .ToListAsync()
    };

    /// <summary>
    /// User + role + profile row are saved together: if any step fails, nothing is kept.
    /// UserManager and the UnitOfWork share the request's DbContext, so one transaction covers all of it.
    /// </summary>
    private async Task<RegistrationResult> CreateUserWithProfileAsync(
        RegisterUserDto dto, string role, Func<ApplicationUser, Task> addProfile)
    {
        var user = new ApplicationUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            FullName = dto.FullName.Trim(),
            IsActive = true
        };

        await unitOfWork.BeginTransactionAsync();

        var created = await userManager.CreateAsync(user, dto.Password);
        if (!created.Succeeded)
        {
            await unitOfWork.RollbackTransactionAsync();
            return FromIdentityErrors(created);
        }

        var addedToRole = await userManager.AddToRoleAsync(user, role);
        if (!addedToRole.Succeeded)
        {
            await unitOfWork.RollbackTransactionAsync();
            return FromIdentityErrors(addedToRole);
        }

        await addProfile(user);
        await unitOfWork.CommitTransactionAsync();   // saves the profile, then commits

        return RegistrationResult.Success(user);
    }

    private static RegistrationResult FromIdentityErrors(IdentityResult identityResult)
    {
        var result = new RegistrationResult();
        foreach (var error in identityResult.Errors)
            result.Errors.Add(new RegistrationError(null, error.Description));
        return result;
    }
}
