using MediCare.Data.DbContexts;
using MediCare.Data.Models;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.DTOs.Notification;
using MediCare.Services.Factories;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using NotificationEntity = MediCare.Data.Models.Entities.Notification;

namespace MediCare.Tests;

/// <summary>
/// T22 – NotifyingAppointmentService: the real AppointmentService (T15) does the work,
/// and each successful change must send exactly the right notification to the right person.
/// </summary>
public class AppointmentNotificationTests
{
    // Same clock idea as AppointmentServiceTests: Tue 1 Dec 2026, 10:00 Cairo time.
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTime BookingDate = new(2026, 12, 3); // Thursday

    private const string DoctorUserId = "doctor-user-1";
    private const string PatientUserId = "patient-user-1";
    private const string AdminUserId = "admin-user-1";

    // ---------- Booking ----------

    [Fact]
    public async Task Create_Succeeds_NotifiesDoctorOfNewBooking()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId);

        var result = await f.Service.CreateAppointmentAsync(f.PatientId, Booking(f.DoctorId));

        Assert.True(result.Succeeded);
        var sent = Assert.Single(f.Notifications.Sent);
        Assert.Equal(NotificationType.AppointmentBooked, sent.Type);
        Assert.Equal(result.Data, sent.Data.AppointmentId);
        Assert.Equal(DoctorUserId, f.RecipientOf(sent));
        Assert.Equal("Patient One", sent.Data.PatientName);
    }

    [Fact]
    public async Task Create_Fails_SendsNothing()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId);

        var result = await f.Service.CreateAppointmentAsync(f.PatientId, Booking(f.DoctorId, new TimeSpan(20, 0, 0)));

        Assert.False(result.Succeeded);
        Assert.Empty(f.Notifications.Sent);
    }

    // ---------- Confirm / Reject ----------

    [Fact]
    public async Task Confirm_NotifiesPatient()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: DoctorUserId);
        var id = await f.BookAsync();

        var result = await f.Service.UpdateAppointmentStatusAsync(id, new UpdateAppointmentStatusDto { Status = AppointmentStatus.Confirmed });

        Assert.True(result.Succeeded);
        var sent = Assert.Single(f.Notifications.Sent);
        Assert.Equal(NotificationType.AppointmentConfirmed, sent.Type);
        Assert.Equal(PatientUserId, f.RecipientOf(sent));
    }

    [Fact]
    public async Task Reject_NotifiesPatientWithReason()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: DoctorUserId);
        var id = await f.BookAsync();

        await f.Service.UpdateAppointmentStatusAsync(id, new UpdateAppointmentStatusDto
        {
            Status = AppointmentStatus.Rejected,
            RejectionReason = "Fully booked that day"
        });

        var sent = Assert.Single(f.Notifications.Sent);
        Assert.Equal(NotificationType.AppointmentRejected, sent.Type);
        Assert.Equal(PatientUserId, f.RecipientOf(sent));
        Assert.Equal("Fully booked that day", sent.Data.RejectionReason);
    }

    [Fact]
    public async Task InvalidStatusChange_SendsNothing()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: DoctorUserId);
        var id = await f.BookAsync();

        // Pending -> Completed is not allowed by AppointmentService
        var result = await f.Service.UpdateAppointmentStatusAsync(id, new UpdateAppointmentStatusDto { Status = AppointmentStatus.Completed });

        Assert.False(result.Succeeded);
        Assert.Empty(f.Notifications.Sent);
    }

    // ---------- Cancel: the other side is told ----------

    [Fact]
    public async Task Cancel_ByPatient_NotifiesDoctor()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId);
        var id = await f.BookAsync();

        await f.Service.CancelAppointmentAsync(id);

        var sent = Assert.Single(f.Notifications.Sent);
        Assert.Equal(NotificationType.AppointmentCancelled, sent.Type);
        Assert.True(sent.Data.CancelledByPatient);
        Assert.Equal(DoctorUserId, f.RecipientOf(sent));
    }

    [Fact]
    public async Task Cancel_ByDoctor_NotifiesPatient()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: DoctorUserId);
        var id = await f.BookAsync();

        await f.Service.CancelAppointmentAsync(id);

        var sent = Assert.Single(f.Notifications.Sent);
        Assert.False(sent.Data.CancelledByPatient);
        Assert.Equal(PatientUserId, f.RecipientOf(sent));
    }

    [Fact]
    public async Task Cancel_ByAdmin_NotifiesPatient()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: AdminUserId);
        var id = await f.BookAsync();

        await f.Service.CancelAppointmentAsync(id);

        Assert.Equal(PatientUserId, f.RecipientOf(Assert.Single(f.Notifications.Sent)));
    }

    [Fact]
    public async Task Cancel_ThroughUpdateStatus_AlsoNotifies()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId);
        var id = await f.BookAsync();

        await f.Service.UpdateAppointmentStatusAsync(id, new UpdateAppointmentStatusDto { Status = AppointmentStatus.Cancelled });

        var sent = Assert.Single(f.Notifications.Sent);
        Assert.Equal(NotificationType.AppointmentCancelled, sent.Type);
        Assert.Equal(DoctorUserId, f.RecipientOf(sent));
    }

    // ---------- Reschedule ----------

    [Fact]
    public async Task Reschedule_ByPatient_AsksDoctorAgain()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId);
        var id = await f.BookAsync();

        var result = await f.Service.RescheduleAppointmentAsync(id, new RescheduleAppointmentDto
        {
            AppointmentDate = BookingDate,
            StartTime = new TimeSpan(15, 0, 0)
        });

        Assert.True(result.Succeeded);
        var sent = Assert.Single(f.Notifications.Sent);
        Assert.Equal(NotificationType.AppointmentBooked, sent.Type);
        Assert.Equal(DoctorUserId, f.RecipientOf(sent));
        Assert.Equal(new TimeSpan(15, 0, 0), sent.Data.StartTime);   // the new time
    }

    [Fact]
    public async Task Reschedule_ByDoctor_DoesNotNotifyDoctor()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: DoctorUserId);
        var id = await f.BookAsync();

        await f.Service.RescheduleAppointmentAsync(id, new RescheduleAppointmentDto
        {
            AppointmentDate = BookingDate,
            StartTime = new TimeSpan(15, 0, 0)
        });

        Assert.Empty(f.Notifications.Sent);
    }

    // ---------- A notification problem never breaks the appointment ----------

    [Fact]
    public async Task NotificationFailure_AppointmentStillSucceeds()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId);
        f.Notifications.ThrowOnSend = true;

        var result = await f.Service.CreateAppointmentAsync(f.PatientId, Booking(f.DoctorId));

        Assert.True(result.Succeeded);
        Assert.NotNull(await f.Db.Appointments.FindAsync(result.Data));
    }

    // ---------- End to end: real NotificationService saves the row and pushes ----------

    [Fact]
    public async Task EndToEnd_Booking_SavesNotificationAndPushesToDoctor()
    {
        await using var f = await Fixture.CreateAsync(signedInAs: PatientUserId, useRealNotificationService: true);

        var result = await f.Service.CreateAppointmentAsync(f.PatientId, Booking(f.DoctorId));

        var saved = await f.Db.Set<NotificationEntity>().SingleAsync();
        Assert.Equal(DoctorUserId, saved.UserId);
        Assert.Equal(result.Data, saved.AppointmentId);
        Assert.Equal(NotificationStatus.Sent, saved.Status);
        Assert.Contains("Patient One", saved.Message);

        var push = Assert.Single(f.Pusher.Pushes);
        Assert.Equal(DoctorUserId, push.UserId);
        Assert.Equal(1, push.UnreadCount);
    }

    // ---------- Test setup ----------

    private static CreateAppointmentDto Booking(int doctorId, TimeSpan? start = null) => new()
    {
        DoctorId = doctorId,
        AppointmentDate = BookingDate,
        StartTime = start ?? new TimeSpan(14, 0, 0),
        Type = AppointmentType.Clinic,
        ReasonForVisit = "Notification test"
    };

    private sealed class Fixture : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public NotifyingAppointmentService Service { get; }
        public FakeNotificationService Notifications { get; } = new();
        public FakePusher Pusher { get; } = new();
        public int DoctorId { get; private init; }
        public int PatientId { get; private init; }

        private readonly NotificationFactory _factory = new();

        private Fixture(ApplicationDbContext db, string signedInAs, bool useRealNotificationService)
        {
            Db = db;
            var uow = new UnitOfWork(db);
            var inner = new AppointmentService(uow, new AppointmentFactory(), new FixedTimeProvider(FixedUtcNow));

            INotificationService notificationService = useRealNotificationService
                ? new NotificationService(uow, _factory, Pusher, NullLogger<NotificationService>.Instance)
                : Notifications;

            Service = new NotifyingAppointmentService(
                inner, uow, notificationService, new FakeCurrentUser(signedInAs),
                NullLogger<NotifyingAppointmentService>.Instance);
        }

        /// <summary>Who would receive this notification (the real factory decides).</summary>
        public string RecipientOf(SentNotification sent) => _factory.Create(sent.Type, sent.Data).UserId;

        /// <summary>Books a valid appointment and forgets the "booked" notification, so tests see only their own.</summary>
        public async Task<int> BookAsync()
        {
            var result = await Service.CreateAppointmentAsync(PatientId, Booking(DoctorId));
            Assert.True(result.Succeeded, result.Error);
            Notifications.Sent.Clear();
            return result.Data;
        }

        public static async Task<Fixture> CreateAsync(string signedInAs, bool useRealNotificationService = false)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"NotificationTests_{Guid.NewGuid()}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var db = new ApplicationDbContext(options);

            var doctor = new Doctor
            {
                User = new ApplicationUser { Id = DoctorUserId, UserName = "doctor1", FullName = "Doctor One", IsActive = true },
                Specialization = new Specialization { Name = "Cardiology", IsActive = true },
                Branch = new Branch { Name = "Main Branch", City = "Cairo", Address = "Test Street" },
                LicenseNumber = "LIC-001",
                ConsultationFee = 500m,
                ApprovalStatus = ApprovalStatus.Approved,
                Schedules =
                [
                    new() { DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), SlotDurationMinutes = 30 }
                ]
            };
            var patient = new Patient
            {
                User = new ApplicationUser { Id = PatientUserId, UserName = "patient1", FullName = "Patient One", IsActive = true },
                DateOfBirth = new DateTime(1995, 1, 1),
                Gender = Gender.Male
            };

            db.AddRange(doctor, patient);
            await db.SaveChangesAsync();

            return new Fixture(db, signedInAs, useRealNotificationService) { DoctorId = doctor.Id, PatientId = patient.Id };
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed record SentNotification(NotificationType Type, AppointmentNotificationData Data);

    /// <summary>Records NotifyAsync calls instead of saving / pushing.</summary>
    private sealed class FakeNotificationService : INotificationService
    {
        public List<SentNotification> Sent { get; } = [];
        public bool ThrowOnSend { get; set; }

        public Task<NotificationDto?> NotifyAsync(NotificationType type, AppointmentNotificationData data)
        {
            if (ThrowOnSend)
                throw new InvalidOperationException("Simulated notification failure");
            Sent.Add(new SentNotification(type, data));
            return Task.FromResult<NotificationDto?>(new NotificationDto());
        }

        public Task<NotificationDto?> SendAsync(NotificationEntity notification) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationDto>> GetRecentAsync(string userId, int take = 10) => throw new NotSupportedException();
        public Task<int> GetUnreadCountAsync(string userId) => throw new NotSupportedException();
        public Task<bool> MarkAsReadAsync(string userId, int notificationId) => throw new NotSupportedException();
        public Task<int> MarkAllAsReadAsync(string userId) => throw new NotSupportedException();
    }

    private sealed class FakePusher : INotificationPusher
    {
        public List<(string UserId, NotificationDto Notification, int UnreadCount)> Pushes { get; } = [];

        public Task PushAsync(string userId, NotificationDto notification, int unreadCount)
        {
            Pushes.Add((userId, notification, unreadCount));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCurrentUser(string? userId) : ICurrentUser
    {
        public string? UserId { get; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
