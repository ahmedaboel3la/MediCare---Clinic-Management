using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Services.DTOs.Doctor;

public class DoctorApprovalDto
{
    [Required]
    public ApprovalStatus Status { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }
}