using MediCare.Data.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations;

public class DoctorVacationConfiguration : IEntityTypeConfiguration<DoctorVacation>
{
    public void Configure(EntityTypeBuilder<DoctorVacation> builder)
    {
        builder.HasOne(v => v.Doctor)
            .WithMany(d => d.Vacations)
            .HasForeignKey(v => v.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
