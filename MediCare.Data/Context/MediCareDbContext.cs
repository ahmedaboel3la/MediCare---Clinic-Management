using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Context;

/// <summary>
/// Identity-only for now (T07). T06 adds the domain DbSets and Fluent API here.
/// </summary>
public class MediCareDbContext(DbContextOptions<MediCareDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            user.Property(u => u.Status).HasConversion<string>().HasMaxLength(20);
        });
    }
}
