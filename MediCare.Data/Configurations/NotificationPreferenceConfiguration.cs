using MediCare.Data.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations;

public class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        // 1:1 with ApplicationUser
        builder.HasOne(n => n.User)
            .WithOne(u => u.NotificationPreference)
            .HasForeignKey<NotificationPreference>(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
