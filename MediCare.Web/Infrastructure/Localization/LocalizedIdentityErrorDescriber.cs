using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Infrastructure.Localization;

/// <summary>Identity's sign-up errors (e-mail taken, weak password…) in the user's language.</summary>
public class LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> L) : IdentityErrorDescriber
{
    private IdentityError Error(string code, string message) => new() { Code = code, Description = message };

    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), L["Email '{0}' is already taken.", email]);

    // UserName = e-mail in this app, so one message is enough (the e-mail one is shown).
    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), L["Email '{0}' is already taken.", userName]);

    public override IdentityError InvalidEmail(string? email)
        => Error(nameof(InvalidEmail), L["Enter a valid email address."]);

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), L["Password must be at least {0} characters.", length]);

    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), L["Password must have at least one number."]);

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), L["Password must have at least one lowercase letter."]);

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), L["Password must have at least one uppercase letter."]);

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Error(nameof(PasswordRequiresNonAlphanumeric), L["Password must have at least one symbol."]);

    public override IdentityError PasswordMismatch()
        => Error(nameof(PasswordMismatch), L["Incorrect password."]);

    public override IdentityError DefaultError()
        => Error(nameof(DefaultError), L["Something went wrong. Please try again."]);
}
