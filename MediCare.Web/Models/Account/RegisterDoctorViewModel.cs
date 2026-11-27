using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Account;

public class RegisterDoctorViewModel : RegisterViewModelBase
{
    // TODO(T06/T11): make this [Required] and fill the dropdown from SpecializationService
    // once the Specialization entity and its seed data exist.
    [Display(Name = "Specialization")]
    public int? SpecializationId { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "License number")]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required, Range(0, 100000)]
    [Display(Name = "Consultation fee")]
    public decimal ConsultationFee { get; set; }

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }
}
