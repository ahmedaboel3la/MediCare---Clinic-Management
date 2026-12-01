
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.BackgroundJobs;

public class AppointmentReminderService(
    IServiceScopeFactory scopeFactory,
    ILogger<AppointmentReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();

                var unitOfWork = scope.ServiceProvider
                    .GetRequiredService<IUnitOfWork>();

                var emailService = scope.ServiceProvider
                    .GetRequiredService<IEmailService>();

                var smsService = scope.ServiceProvider
                    .GetRequiredService<ISmsService>();

                var now = DateTime.UtcNow;

                var appointments = await unitOfWork.Repository<Appointment>()
                    .Query()
                    .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                    .Where(a => a.Status == AppointmentStatus.Confirmed)
                    .ToListAsync(stoppingToken);

                foreach (var appointment in appointments)
                {
                    var appointmentDateTime =
                        appointment.AppointmentDate.Date + appointment.StartTime;

                    // Send reminder approximately 24 hours before appointment.
                    if (appointmentDateTime <= now ||
                        appointmentDateTime > now.AddHours(24))
                        continue;

                    var patient = appointment.Patient;
                    var user = patient.User;

                    if (appointment.RemindByEmail &&
                        !await ReminderAlreadySent(
                            unitOfWork, appointment.Id, NotificationChannel.Email))
                    {
                        await SendReminder(
                            unitOfWork,
                            appointment.Id,
                            patient.UserId,
                            user.Email,
                            NotificationChannel.Email,
                            emailService,
                            smsService,
                            appointmentDateTime);
                    }

                    if (appointment.RemindBySms &&
                        !await ReminderAlreadySent(
                            unitOfWork, appointment.Id, NotificationChannel.Sms))
                    {
                        await SendReminder(
                            unitOfWork,
                            appointment.Id,
                            patient.UserId,
                            user.PhoneNumber,
                            NotificationChannel.Sms,
                            emailService,
                            smsService,
                            appointmentDateTime);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while sending appointment reminders.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private static async Task<bool> ReminderAlreadySent(
        IUnitOfWork unitOfWork,
        int appointmentId,
        NotificationChannel channel)
    {
        return await unitOfWork.Repository<Notification>()
            .Query()
            .AnyAsync(n =>
                n.AppointmentId == appointmentId &&
                n.Type == NotificationType.Reminder &&
                n.Channel == channel &&
                n.Status == NotificationStatus.Sent);
    }

    private static async Task SendReminder(
        IUnitOfWork unitOfWork,
        int appointmentId,
        string userId,
        string? contact,
        NotificationChannel channel,
        IEmailService emailService,
        ISmsService smsService,
        DateTime appointmentDateTime)
    {
        if (string.IsNullOrWhiteSpace(contact))
            return;

        var notification = new Notification
        {
            UserId = userId,
            AppointmentId = appointmentId,
            Channel = channel,
            Type = NotificationType.Reminder,
            Title = "Appointment Reminder",
            Message = $"You have an appointment on {appointmentDateTime:g}.",
            Status = NotificationStatus.Pending,
            ScheduledFor = appointmentDateTime.AddHours(-24),
            CreatedAt = DateTime.UtcNow
        };

        await unitOfWork.Repository<Notification>().AddAsync(notification);
        await unitOfWork.SaveChangesAsync();

        try
        {
            if (channel == NotificationChannel.Email)
            {
                await emailService.SendEmailAsync(
                    contact,
                    notification.Title,
                    notification.Message);
            }
            else
            {
                await smsService.SendSmsAsync(
                    contact,
                    notification.Message);
            }

            notification.Status = NotificationStatus.Sent;
            notification.SentAt = DateTime.UtcNow;
        }
        catch
        {
            notification.Status = NotificationStatus.Failed;
            throw;
        }
        finally
        {
            unitOfWork.Repository<Notification>().Update(notification);
            await unitOfWork.SaveChangesAsync();
        }
    }
}
