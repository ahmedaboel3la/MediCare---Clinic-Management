using MediCare.Data.Models;

namespace MediCare.Services.DTOs.Account;

/// <summary>An error tied to a form field (Field = property name) or to the whole form (Field = null).</summary>
public record RegistrationError(string? Field, string Message);

public class RegistrationResult
{
    public bool Succeeded => Errors.Count == 0;

    /// <summary>The created user, so the controller can sign the patient in.</summary>
    public ApplicationUser? User { get; init; }

    public List<RegistrationError> Errors { get; } = [];

    public static RegistrationResult Success(ApplicationUser user) => new() { User = user };

    public static RegistrationResult Fail(string? field, string message)
    {
        var result = new RegistrationResult();
        result.Errors.Add(new RegistrationError(field, message));
        return result;
    }
}
