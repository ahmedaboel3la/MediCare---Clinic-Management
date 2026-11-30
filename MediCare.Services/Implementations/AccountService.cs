using MediCare.Data.DbContexts;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Account;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public class AccountService(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IAccountService
{
    public async Task<RegistrationResult> RegisterPatientAsync(RegisterUserDto user, CreatePatientDto patient)
    {
        if (patient.DateOfBirth.Date >= DateTime.Today || patient.DateOfBirth.Year < 1900)
            return RegistrationResult.Fail(nameof(patient.DateOfBirth), "Enter a valid date of birth.");

        return await CreateUserWithProfileAsync(user, Roles.Patient, newUser =>
            db.Patients.Add(new Patient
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
        if (!await db.Specializations.AnyAsync(s => s.Id == doctor.SpecializationId && s.IsActive))
            return RegistrationResult.Fail(nameof(doctor.SpecializationId), "Choose a specialization from the list.");

        if (!await db.Branches.AnyAsync(b => b.Id == doctor.BranchId))
            return RegistrationResult.Fail(nameof(doctor.BranchId), "Choose a branch from the list.");

        var license = doctor.LicenseNumber.Trim();
        if (await db.Doctors.AnyAsync(d => d.LicenseNumber == license))
            return RegistrationResult.Fail(nameof(doctor.LicenseNumber), "This license number is already registered.");

        return await CreateUserWithProfileAsync(user, Roles.Doctor, newUser =>
        {
            newUser.ProfileImagePath = profileImagePath;
            db.Doctors.Add(new Doctor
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
        var approval = await db.Doctors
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
        Specializations = await db.Specializations
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new LookupItemDto(s.Id, s.Name))
            .ToListAsync(),
        Branches = await db.Branches
            .OrderBy(b => b.Name)
            .Select(b => new LookupItemDto(b.Id, b.Name + " - " + b.City))
            .ToListAsync()
    };

    /// <summary>
    /// User + role + profile row are saved together: if any step fails, nothing is kept.
    /// UserManager uses the same scoped DbContext, so the transaction covers all of it.
    /// </summary>
    private async Task<RegistrationResult> CreateUserWithProfileAsync(
        RegisterUserDto dto, string role, Action<ApplicationUser> addProfile)
    {
        var user = new ApplicationUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            FullName = dto.FullName.Trim(),
            IsActive = true
        };

        await using var transaction = await db.Database.BeginTransactionAsync();

        var created = await userManager.CreateAsync(user, dto.Password);
        if (!created.Succeeded)
            return FromIdentityErrors(created);

        var addedToRole = await userManager.AddToRoleAsync(user, role);
        if (!addedToRole.Succeeded)
            return FromIdentityErrors(addedToRole);

        addProfile(user);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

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
