using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.MedicalDocument;

public class MedicalDocumentDto
{
    public int Id { get; set; }

    public int MedicalRecordId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public DocumentType DocumentType { get; set; }

    public DateTime UploadedAt { get; set; }
}