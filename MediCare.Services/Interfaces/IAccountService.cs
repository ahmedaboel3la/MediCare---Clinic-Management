using MediCare.Data.Models;
using MediCare.Services.DTOs.Account;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.DTOs.Patient;

namespace MediCare.Services.Interfaces;

public interface IAccountService
{
    /// <summary>Creates the user (role Patient) and the Patient profile in one transaction.</summary>
    Task<RegistrationResult> RegisterPatientAsync(RegisterUserDto user, CreatePatientDto patient);

    /// <summary>Creates the user (role Doctor) and a Pending Doctor profile in one transaction.</summary>
    Task<RegistrationResult> RegisterDoctorAsync(RegisterUserDto user, CreateDoctorDto doctor, string? profileImagePath);

    /// <summary>Decides whether this user may sign in right now.</summary>
    Task<AccountAccess> GetAccessAsync(ApplicationUser user);

    /// <summary>Active specializations and all branches, for the doctor form.</summary>
    Task<RegistrationLookupsDto> GetRegistrationLookupsAsync();
}
