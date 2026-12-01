using MediCare.Data.DbContexts;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Identity;

// Starting data so a fresh database is usable (T06 follow-up):
//  - specializations and branches, only when the table is still empty (never touches existing data)
//  - the first Admin account, only when SeedAdmin:Email / SeedAdmin:Password are configured
//    (no password lives in the code or in Git; see docs/SETUP.md)
// Safe to run on every startup.
public static class DataSeeder
{
    private static readonly (string Name, string Description)[] Specializations =
    [
        ("Cardiology", "Heart and blood vessels"),
        ("Dermatology", "Skin, hair and nails"),
        ("Pediatrics", "Children's health"),
        ("Orthopedics", "Bones, joints and muscles"),
        ("Neurology", "Brain and nervous system"),
        ("Ophthalmology", "Eyes and vision"),
        ("ENT", "Ear, nose and throat"),
        ("Dentistry", "Teeth and gums"),
        ("Internal Medicine", "Adult general medicine"),
        ("Gynecology", "Women's health")
    ];

    private static readonly (string Name, string City, string Address, string Phone)[] Branches =
    [
        ("Downtown", "Cairo", "12 Tahrir St", "0225550100"),
        ("Maadi", "Cairo", "9 Road 233", "0225550200"),
        ("Nasr City", "Cairo", "45 Abbas El Akkad St", "0225550300")
    ];

    public static async Task SeedReferenceDataAsync(ApplicationDbContext db)
    {
        if (!await db.Specializations.AnyAsync())
        {
            db.Specializations.AddRange(Specializations.Select(s =>
                new Specialization { Name = s.Name, Description = s.Description, IsActive = true }));
        }

        if (!await db.Branches.AnyAsync())
        {
            db.Branches.AddRange(Branches.Select(b =>
                new Branch { Name = b.Name, City = b.City, Address = b.Address, Phone = b.Phone }));
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Creates the first Admin if <paramref name="email"/> and <paramref name="password"/> are set and no user
    /// with that email exists. Returns a message for the startup log (null when there was nothing to do).
    /// </summary>
    public static async Task<string?> SeedAdminAsync(UserManager<ApplicationUser> users, string? email, string? password, string? fullName)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return null;

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await users.IsInRoleAsync(existing, Roles.Admin))
                return $"SeedAdmin: {email} already exists but is not an Admin; left unchanged.";
            return null;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Clinic Admin" : fullName.Trim(),
            IsActive = true
        };

        var created = await users.CreateAsync(admin, password);
        if (!created.Succeeded)
            return "SeedAdmin: could not create the admin – " + string.Join(" ", created.Errors.Select(e => e.Description));

        await users.AddToRoleAsync(admin, Roles.Admin);
        return $"SeedAdmin: created admin account {email}.";
    }
}
