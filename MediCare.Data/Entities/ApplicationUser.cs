using MediCare.Data.Enums;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

/// <summary>
/// The Identity user shared by all roles. Role-specific data (Doctor, Patient)
/// lives in its own entity linked to this user by UserId.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public AccountStatus Status { get; set; } = AccountStatus.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
