using MediCare.Services.DTOs.MedicalRecord;

namespace MediCare.Services.Interfaces;

public interface IMedicalRecordService
{
    Task<MedicalRecordDto?> GetMedicalRecordByIdAsync(int id);

    Task<MedicalRecordDetailsDto?> GetMedicalRecordDetailsAsync(int id);

    Task<IEnumerable<MedicalRecordDto>> GetPatientMedicalRecordsAsync(int patientId);

    Task<IEnumerable<MedicalRecordDto>> GetDoctorMedicalRecordsAsync(int doctorId);

    Task<bool> CreateMedicalRecordAsync(
        int patientId,
        int doctorId,
        CreateMedicalRecordDto dto);

    Task<bool> UpdateMedicalRecordAsync(
        int id,
        UpdateMedicalRecordDto dto);

    Task<bool> DeleteMedicalRecordAsync(int id);
}