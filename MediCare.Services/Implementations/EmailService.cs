
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace MediCare.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly SendGridClient _client;
    private readonly EmailAddress _from;

    public EmailService(IConfiguration configuration)
    {
        var apiKey = configuration["SendGrid:ApiKey"];
        var fromEmail = configuration["SendGrid:FromEmail"];
        var fromName = configuration["SendGrid:FromName"];

        _client = new SendGridClient(apiKey);
        _from = new EmailAddress(fromEmail, fromName);
    }

    public async Task SendEmailAsync(
        string to,
        string subject,
        string htmlContent)
    {
        var message = MailHelper.CreateSingleEmail(
            _from,
            new EmailAddress(to),
            subject,
            plainTextContent: null,
            htmlContent: htmlContent
        );

        var response = await _client.SendEmailAsync(message);

        if ((int)response.StatusCode >= 400)
            throw new Exception("Failed to send email.");
    }
}
