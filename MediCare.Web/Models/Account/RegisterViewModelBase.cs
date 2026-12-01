using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Account;

/// <summary>Fields every role fills in when registering.</summary>
public abstract class RegisterViewModelBase
{
    [Required, StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, Phone]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    // T05: same rule as the Identity password options in Program.cs, so the browser checks it before submitting.
    [RegularExpression(@"^(?=.*[a-z])(?=.*\d).{8,}$",
        ErrorMessage = "Password needs at least 8 characters, a lowercase letter and a number.")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
