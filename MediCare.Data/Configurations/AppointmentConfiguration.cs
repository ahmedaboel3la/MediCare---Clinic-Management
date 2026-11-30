using MediCare.Data.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        // Restrict avoids SQL Server "multiple cascade paths" errors
        // and protects history: a doctor/patient with appointments can't be hard-deleted.
        builder.HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Fee).HasPrecision(10, 2);

        // Double-booking protection at DB level:
        // same doctor + date + start time is allowed only if the old one is Rejected/Cancelled.
        // Status values: Pending=0, Confirmed=1, Rejected=2, Cancelled=3, Completed=4
        builder.HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.StartTime })
            .IsUnique()
            .HasFilter("[Status] IN (0, 1, 4)");
    }
}
