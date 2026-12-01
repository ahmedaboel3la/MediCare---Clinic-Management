
using MediCare.Services.DTOs.Patient;

namespace MediCare.Services.Interfaces;

public interface IPatientService
{
    // Patient Profile
    Task<PatientDto?> GetPatientByIdAsync(int id);

    Task<PatientDetailsDto?> GetPatientDetailsAsync(int id);

    Task<IEnumerable<PatientDto>> GetAllPatientsAsync();

    Task<bool> CreatePatientAsync(string userId,CreatePatientDto dto);

    Task<bool> UpdatePatientAsync(int id,UpdatePatientDto dto);

    // Patient Search
    Task<IEnumerable<PatientDto>> SearchPatientsAsync(PatientSearchDto searchDto);

    // Patient Allergies
    Task<IEnumerable<PatientAllergyDto>> GetPatientAllergiesAsync(int patientId);

    Task<bool> AddPatientAllergyAsync(int patientId,CreatePatientAllergyDto dto);

    Task<bool> UpdatePatientAllergyAsync(int allergyId,UpdatePatientAllergyDto dto);

    Task<bool> DeletePatientAllergyAsync(int allergyId);
}
