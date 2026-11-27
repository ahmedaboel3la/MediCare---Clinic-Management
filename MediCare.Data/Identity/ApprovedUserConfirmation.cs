using MediCare.Data.Entities;
using MediCare.Data.Enums;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Identity;

/// <summary>
/// Lets only Active accounts sign in. With SignIn.RequireConfirmedAccount = true,
/// a Pending or Rejected user gets SignInResult.NotAllowed.
/// </summary>
public class ApprovedUserConfirmation : IUserConfirmation<ApplicationUser>
{
    public Task<bool> IsConfirmedAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
        => Task.FromResult(user.Status == AccountStatus.Active);
}
