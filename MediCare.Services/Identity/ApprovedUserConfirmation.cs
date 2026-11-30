using MediCare.Data.Models;
using MediCare.Services.DTOs.Account;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Services.Identity;

/// <summary>
/// Identity calls this on every sign-in because SignIn.RequireConfirmedAccount = true.
/// Returning false makes the sign-in result NotAllowed (inactive user or unapproved doctor).
/// </summary>
public class ApprovedUserConfirmation(IAccountService accountService) : IUserConfirmation<ApplicationUser>
{
    public async Task<bool> IsConfirmedAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
        => await accountService.GetAccessAsync(user) == AccountAccess.Allowed;
}
