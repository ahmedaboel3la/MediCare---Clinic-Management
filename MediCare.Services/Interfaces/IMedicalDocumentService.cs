using MediCare.Services.DTOs.MedicalDocument;

namespace MediCare.Services.Interfaces;

public interface IMedicalDocumentService
{
    Task<IEnumerable<MedicalDocumentDto>> GetDocumentsByMedicalRecordIdAsync(
        int medicalRecordId);

    Task<MedicalDocumentDto?> GetDocumentByIdAsync(int id);

    Task<bool> UploadDocumentAsync(
    int medicalRecordId,
    Stream fileStream,
    CreateMedicalDocumentDto dto);

    Task<bool> DeleteDocumentAsync(int id);
}