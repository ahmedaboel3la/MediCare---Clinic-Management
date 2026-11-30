
using MediCare.Services.DTOs.Prescription;
using MediCare.Services.DTOs.PrescriptionItem;

namespace MediCare.Services.Interfaces;

public interface IPrescriptionService
{
    // Get prescriptions
    Task<PrescriptionDto?> GetPrescriptionByIdAsync(int id);

    Task<PrescriptionDetailsDto?> GetPrescriptionDetailsAsync(int id);

    Task<IEnumerable<PrescriptionDto>> GetPatientPrescriptionsAsync(int patientId);

    Task<IEnumerable<PrescriptionDto>> GetDoctorPrescriptionsAsync(int doctorId);

    // Create and update prescription
    Task<bool> CreatePrescriptionAsync(
        int patientId,
        int doctorId,
        CreatePrescriptionDto dto);

    Task<bool> UpdatePrescriptionAsync(
        int id,
        UpdatePrescriptionDto dto);

    Task<bool> DeletePrescriptionAsync(int id);

    // Manage prescription items
    Task<bool> AddItemAsync(
        int prescriptionId,
        CreatePrescriptionItemDto dto);

    Task<bool> UpdateItemAsync(
        int itemId,
        UpdatePrescriptionItemDto dto);

    Task<bool> DeleteItemAsync(int itemId);
}
