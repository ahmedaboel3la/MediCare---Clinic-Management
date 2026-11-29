namespace MediCare.Data.Models.Enums;

// Use these constants when seeding roles and in [Authorize(Roles = Roles.Doctor)]
public static class Roles
{
    public const string Patient = "Patient";
    public const string Doctor = "Doctor";
    public const string Admin = "Admin";
}
