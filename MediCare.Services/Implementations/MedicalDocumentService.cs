
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.MedicalDocument;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public class MedicalDocumentService(
    IUnitOfWork unitOfWork,
    IFileStorageService fileStorageService) : IMedicalDocumentService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IFileStorageService _fileStorageService = fileStorageService;

    public async Task<IEnumerable<MedicalDocumentDto>> GetDocumentsByMedicalRecordIdAsync(
        int medicalRecordId)
    {
        var documents = await _unitOfWork.Repository<MedicalDocument>()
            .Query()
            .Where(d => d.MedicalRecordId == medicalRecordId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();

        return documents.Select(MapToDto);
    }

    public async Task<MedicalDocumentDto?> GetDocumentByIdAsync(int id)
    {
        var document = await _unitOfWork.Repository<MedicalDocument>()
            .GetByIdAsync(id);

        return document == null ? null : MapToDto(document);
    }

    public async Task<bool> UploadDocumentAsync(
        int medicalRecordId,
        Stream fileStream,
        CreateMedicalDocumentDto dto)
    {
        var medicalRecord = await _unitOfWork.Repository<MedicalRecord>()
            .GetByIdAsync(medicalRecordId);

        if (medicalRecord == null)
            return false;

        var storedFileName = await _fileStorageService.UploadAsync(
            fileStream,
            dto.FileName,
            dto.ContentType);

        var document = new MedicalDocument
        {
            MedicalRecordId = medicalRecordId,
            FileName = dto.FileName,
            FilePath = storedFileName,
            ContentType = dto.ContentType,
            DocumentType = dto.DocumentType,
            UploadedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<MedicalDocument>().AddAsync(document);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteDocumentAsync(int id)
    {
        var document = await _unitOfWork.Repository<MedicalDocument>()
            .GetByIdAsync(id);

        if (document == null)
            return false;

        _unitOfWork.Repository<MedicalDocument>().Remove(document);
        await _unitOfWork.SaveChangesAsync();

        await _fileStorageService.DeleteAsync(document.FilePath);

        return true;
    }

    private static MedicalDocumentDto MapToDto(MedicalDocument document)
    {
        return new MedicalDocumentDto
        {
            Id = document.Id,
            MedicalRecordId = document.MedicalRecordId,
            FileName = document.FileName,
            ContentType = document.ContentType,
            DocumentType = document.DocumentType,
            UploadedAt = document.UploadedAt
        };
    }
}
