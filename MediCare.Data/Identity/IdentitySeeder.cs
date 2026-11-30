using MediCare.Data.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Identity;

public static class IdentitySeeder
{
    private static readonly string[] AllRoles = [Roles.Patient, Roles.Doctor, Roles.Admin];

    /// <summary>Creates the three roles if they are missing. Safe to run on every startup.</summary>
    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in AllRoles)
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create role '{role}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
    }
}
