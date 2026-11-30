using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models.Enums;

namespace MediCare.Web.Models.Account;

public class RegisterPatientViewModel : RegisterViewModelBase
{
    [Required(ErrorMessage = "Date of birth is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    public Gender? Gender { get; set; }
}
