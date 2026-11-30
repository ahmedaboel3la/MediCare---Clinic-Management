namespace MediCare.Services.DTOs.Account;

/// <summary>Login data shared by every role (goes into AspNetUsers).</summary>
public class RegisterUserDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
