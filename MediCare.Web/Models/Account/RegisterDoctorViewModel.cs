using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Models.Account;

public class RegisterDoctorViewModel : RegisterViewModelBase
{
    [Required(ErrorMessage = "Specialization is required.")]
    [Display(Name = "Specialization")]
    public int? SpecializationId { get; set; }

    [Required(ErrorMessage = "Branch is required.")]
    [Display(Name = "Branch")]
    public int? BranchId { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "License number")]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required, Range(0, 100000)]
    [Display(Name = "Consultation fee")]
    public decimal? ConsultationFee { get; set; }

    [Range(0, 70)]
    [Display(Name = "Years of experience")]
    public int YearsOfExperience { get; set; }

    [StringLength(1000)]
    public string? Bio { get; set; }

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    // Dropdown options, filled by the controller (not posted back).
    [ValidateNever] public IEnumerable<SelectListItem> Specializations { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> Branches { get; set; } = [];
}
