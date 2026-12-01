using MediCare.Data.DbContexts;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.Factories;
using MediCare.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace MediCare.Tests;

public class AppointmentServiceTests
{
    // The fake clock makes tests deterministic. Cairo local time is 10:00 AM on Dec 1, 2026.
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTime BookingDate = new(2026, 12, 3); // Thursday
    private static readonly TimeSpan WorkStart = new(9, 0, 0);
    private static readonly TimeSpan WorkEnd = new(17, 0, 0);

    [Fact]
    public async Task CreateAppointmentAsync_ValidRequest_CreatesPendingAppointment()
    {
        await using var fixture = await TestFixture.CreateAsync();

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(fixture.DoctorId));

        Assert.True(result.Succeeded);
        Assert.True(result.Data > 0);

        var saved = await fixture.Db.Appointments.FindAsync(result.Data);
        Assert.NotNull(saved);
        Assert.Equal(AppointmentStatus.Pending, saved.Status);
        Assert.Equal(new TimeSpan(14, 30, 0), saved.EndTime);
        Assert.Equal(500m, saved.Fee);
    }

    [Fact]
    public async Task CreateAppointmentAsync_DoctorNotApprovedOrInactive_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(doctorApproved: false);

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(fixture.DoctorId));

        Assert.False(result.Succeeded);
        Assert.Contains("not available", result.Error!, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await fixture.Db.Appointments.ToListAsync());
    }

    [Fact]
    public async Task CreateAppointmentAsync_DoctorOnVacation_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(doctorOnVacation: true);

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(fixture.DoctorId));

        Assert.False(result.Succeeded);
        Assert.Contains("vacation", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAppointmentAsync_OutsideWorkingHours_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync();

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(fixture.DoctorId, new TimeSpan(16, 45, 0)));

        Assert.False(result.Succeeded);
        Assert.Contains("outside", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAppointmentAsync_NotOnSlotBoundary_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync();

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(fixture.DoctorId, new TimeSpan(14, 15, 0)));

        Assert.False(result.Succeeded);
        Assert.Contains("available slots", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAppointmentAsync_DoctorAlreadyBookedAtThatTime_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.SecondPatientId, NewBooking(fixture.DoctorId));

        Assert.False(result.Succeeded);
        Assert.Contains("already booked", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAppointmentAsync_PatientAlreadyHasAppointmentAtThatTime_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(seedPatientAppointmentWithOtherDoctor: true);

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(fixture.SecondDoctorId));

        Assert.False(result.Succeeded);
        Assert.Contains("another appointment", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CancelAppointmentAsync_PendingFutureAppointment_CancelsAppointment()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();

        var result = await fixture.Service.CancelAppointmentAsync(appointment.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
    }

    [Fact]
    public async Task RescheduleAppointmentAsync_ValidNewSlot_UpdatesTimeAndReturnsToPending()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();

        var result = await fixture.Service.RescheduleAppointmentAsync(
            appointment.Id,
            new RescheduleAppointmentDto
            {
                AppointmentDate = BookingDate,
                StartTime = new TimeSpan(15, 0, 0)
            });

        Assert.True(result.Succeeded);
        Assert.Equal(new TimeSpan(15, 0, 0), appointment.StartTime);
        Assert.Equal(new TimeSpan(15, 30, 0), appointment.EndTime);
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
    }

    [Fact]
    public async Task RescheduleAppointmentAsync_ConflictingSlot_ReturnsFailureAndKeepsOriginalTime()
    {
        await using var fixture = await TestFixture.CreateAsync(seedTwoDoctorAppointments: true);
        var appointment = await fixture.Db.Appointments
            .Where(a => a.PatientId == fixture.PatientId)
            .SingleAsync();

        var result = await fixture.Service.RescheduleAppointmentAsync(
            appointment.Id,
            new RescheduleAppointmentDto
            {
                AppointmentDate = BookingDate,
                StartTime = new TimeSpan(15, 0, 0)
            });

        Assert.False(result.Succeeded);
        Assert.Equal(new TimeSpan(14, 0, 0), appointment.StartTime);
    }

    [Fact]
    public async Task CreateAppointmentAsync_PatientDoesNotExist_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync();

        var result = await fixture.Service.CreateAppointmentAsync(
            999999, NewBooking(fixture.DoctorId));

        Assert.False(result.Succeeded);
        Assert.Contains("Patient not found", result.Error!, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await fixture.Db.Appointments.ToListAsync());
    }

    [Fact]
    public async Task CreateAppointmentAsync_DoctorInactive_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(doctorActive: false);
        var result = await fixture.Service.CreateAppointmentAsync(fixture.PatientId, NewBooking(fixture.DoctorId));
        Assert.False(result.Succeeded);
        Assert.Contains("not available", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAppointmentAsync_DoctorDoesNotExist_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync();

        var result = await fixture.Service.CreateAppointmentAsync(
            fixture.PatientId, NewBooking(999999));

        Assert.False(result.Succeeded);
        Assert.Contains("doctor is not available", result.Error!, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await fixture.Db.Appointments.ToListAsync());
    }

    [Fact]
    public async Task CreateAppointmentAsync_DoctorDayOff_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(doctorDayOff: true);
        var result = await fixture.Service.CreateAppointmentAsync(fixture.PatientId, NewBooking(fixture.DoctorId));
        Assert.False(result.Succeeded);
        Assert.Contains("doesn't work", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAppointmentAsync_PastDate_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync();
        var pastBooking = NewBooking(fixture.DoctorId);
        pastBooking.AppointmentDate = new DateTime(2026, 11, 30);

        var result = await fixture.Service.CreateAppointmentAsync(fixture.PatientId, pastBooking);

        Assert.False(result.Succeeded);
        Assert.Contains("past", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CancelAppointmentAsync_CompletedAppointment_ReturnsFailure()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();
        appointment.Status = AppointmentStatus.Completed;
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Service.CancelAppointmentAsync(appointment.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
    }

    [Fact]
    public async Task CancelAppointmentAsync_ConfirmedFutureAppointment_CancelsAppointment()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();
        appointment.Status = AppointmentStatus.Confirmed;
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Service.CancelAppointmentAsync(appointment.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
    }

    [Fact]
    public async Task RescheduleAppointmentAsync_OutsideWorkingHours_ReturnsFailureAndKeepsOriginalTime()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();

        var result = await fixture.Service.RescheduleAppointmentAsync(
            appointment.Id,
            new RescheduleAppointmentDto
            {
                AppointmentDate = BookingDate,
                StartTime = new TimeSpan(16, 45, 0)
            });

        Assert.False(result.Succeeded);
        Assert.Equal(new TimeSpan(14, 0, 0), appointment.StartTime);
    }

    [Fact]
    public async Task UpdateAppointmentStatusAsync_PendingAppointment_CanBeConfirmed()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();

        var result = await fixture.Service.UpdateAppointmentStatusAsync(
            appointment.Id,
            new UpdateAppointmentStatusDto { Status = AppointmentStatus.Confirmed });

        Assert.True(result.Succeeded);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    [Fact]
    public async Task UpdateAppointmentStatusAsync_ConfirmedAppointment_CannotBeRejected()
    {
        await using var fixture = await TestFixture.CreateAsync(seedDoctorAppointment: true);
        var appointment = await fixture.Db.Appointments.SingleAsync();
        appointment.Status = AppointmentStatus.Confirmed;
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.Service.UpdateAppointmentStatusAsync(
            appointment.Id,
            new UpdateAppointmentStatusDto { Status = AppointmentStatus.Rejected });

        Assert.False(result.Succeeded);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    private static CreateAppointmentDto NewBooking(int doctorId, TimeSpan? start = null) => new()
    {
        DoctorId = doctorId,
        AppointmentDate = BookingDate,
        StartTime = start ?? new TimeSpan(14, 0, 0),
        Type = AppointmentType.Clinic,
        ReasonForVisit = "Unit test appointment"
    };

    private sealed class TestFixture : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public AppointmentService Service { get; }
        public int DoctorId { get; }
        public int SecondDoctorId { get; }
        public int PatientId { get; }
        public int SecondPatientId { get; }

        private TestFixture(ApplicationDbContext db, int doctorId, int secondDoctorId,
            int patientId, int secondPatientId)
        {
            Db = db;
            DoctorId = doctorId;
            SecondDoctorId = secondDoctorId;
            PatientId = patientId;
            SecondPatientId = secondPatientId;
            Service = new AppointmentService(
                new UnitOfWork(Db), new AppointmentFactory(), new FixedTimeProvider(FixedUtcNow));
        }

        public static async Task<TestFixture> CreateAsync(
            bool doctorApproved = true,
            bool doctorActive = true,
            bool doctorDayOff = false,
            bool doctorOnVacation = false,
            bool seedDoctorAppointment = false,
            bool seedPatientAppointmentWithOtherDoctor = false,
            bool seedTwoDoctorAppointments = false)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"AppointmentTests_{Guid.NewGuid()}")
                // EF InMemory does not implement transactions. The service's transaction calls
                // are allowed to run as no-ops; assertions still verify service validation and persistence.
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            var db = new ApplicationDbContext(options);

            var specialization = new Specialization { Name = "Cardiology", IsActive = true };
            var branch = new Branch { Name = "Main Branch", City = "Cairo", Address = "Test Street" };
            var doctorUser = new ApplicationUser { Id = "doctor-user-1", UserName = "doctor1", FullName = "Doctor One", IsActive = doctorActive };
            var secondDoctorUser = new ApplicationUser { Id = "doctor-user-2", UserName = "doctor2", FullName = "Doctor Two", IsActive = true };
            var patientUser = new ApplicationUser { Id = "patient-user-1", UserName = "patient1", FullName = "Patient One", IsActive = true };
            var secondPatientUser = new ApplicationUser { Id = "patient-user-2", UserName = "patient2", FullName = "Patient Two", IsActive = true };

            var doctor = new Doctor
            {
                User = doctorUser,
                Specialization = specialization,
                Branch = branch,
                LicenseNumber = "LIC-001",
                ConsultationFee = 500m,
                ApprovalStatus = doctorApproved ? ApprovalStatus.Approved : ApprovalStatus.Pending,
                Schedules = new List<DoctorSchedule>
                {
                    new() { DayOfWeek = DayOfWeek.Thursday, StartTime = WorkStart, EndTime = WorkEnd, SlotDurationMinutes = 30, IsDayOff = doctorDayOff }
                }
            };

            var secondDoctor = new Doctor
            {
                User = secondDoctorUser,
                Specialization = specialization,
                Branch = branch,
                LicenseNumber = "LIC-002",
                ConsultationFee = 600m,
                ApprovalStatus = ApprovalStatus.Approved,
                Schedules = new List<DoctorSchedule>
                {
                    new() { DayOfWeek = DayOfWeek.Thursday, StartTime = WorkStart, EndTime = WorkEnd, SlotDurationMinutes = 30 }
                }
            };

            var patient = new Patient { User = patientUser, DateOfBirth = new DateTime(1995, 1, 1), Gender = Gender.Male };
            var secondPatient = new Patient { User = secondPatientUser, DateOfBirth = new DateTime(1994, 1, 1), Gender = Gender.Female };

            db.AddRange(doctor, secondDoctor, patient, secondPatient);

            if (doctorOnVacation)
            {
                doctor.Vacations.Add(new DoctorVacation
                {
                    StartDate = BookingDate,
                    EndDate = BookingDate,
                    Reason = "Test vacation"
                });
            }

            if (seedDoctorAppointment || seedTwoDoctorAppointments)
            {
                db.Appointments.Add(new Appointment
                {
                    Doctor = doctor,
                    Patient = secondPatient,
                    AppointmentDate = BookingDate,
                    StartTime = new TimeSpan(14, 0, 0),
                    EndTime = new TimeSpan(14, 30, 0),
                    Type = AppointmentType.Clinic,
                    Status = AppointmentStatus.Pending,
                    Fee = 500m
                });
            }

            if (seedPatientAppointmentWithOtherDoctor)
            {
                db.Appointments.Add(new Appointment
                {
                    Doctor = secondDoctor,
                    Patient = patient,
                    AppointmentDate = BookingDate,
                    StartTime = new TimeSpan(14, 0, 0),
                    EndTime = new TimeSpan(14, 30, 0),
                    Type = AppointmentType.Clinic,
                    Status = AppointmentStatus.Pending,
                    Fee = 600m
                });
            }

            if (seedTwoDoctorAppointments)
            {
                db.Appointments.Add(new Appointment
                {
                    Doctor = doctor,
                    Patient = patient,
                    AppointmentDate = BookingDate,
                    StartTime = new TimeSpan(14, 0, 0),
                    EndTime = new TimeSpan(14, 30, 0),
                    Type = AppointmentType.Clinic,
                    Status = AppointmentStatus.Pending,
                    Fee = 500m
                });
                db.Appointments.Add(new Appointment
                {
                    Doctor = doctor,
                    Patient = secondPatient,
                    AppointmentDate = BookingDate,
                    StartTime = new TimeSpan(15, 0, 0),
                    EndTime = new TimeSpan(15, 30, 0),
                    Type = AppointmentType.Clinic,
                    Status = AppointmentStatus.Pending,
                    Fee = 500m
                });
            }

            await db.SaveChangesAsync();
            return new TestFixture(db, doctor.Id, secondDoctor.Id, patient.Id, secondPatient.Id);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
