namespace MediCare.Data.Identity;

/// <summary>
/// Role names. Use these instead of string literals, e.g.
/// [Authorize(Roles = AppRoles.Doctor)].
/// </summary>
public static class AppRoles
{
    public const string Patient = "Patient";
    public const string Doctor = "Doctor";
    public const string Admin = "Admin";

    public static readonly string[] All = [Patient, Doctor, Admin];
}
