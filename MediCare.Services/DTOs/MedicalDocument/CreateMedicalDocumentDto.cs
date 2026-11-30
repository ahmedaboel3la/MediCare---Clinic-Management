using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.MedicalDocument;

public class CreateMedicalDocumentDto
{
    [Required, MaxLength(200)]
    public string FileName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public DocumentType DocumentType { get; set; } = DocumentType.Other;
}