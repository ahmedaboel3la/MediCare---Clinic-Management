using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Account;

public class RegisterPatientViewModel : RegisterViewModelBase
{
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }
}
