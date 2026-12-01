
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services.Implementations;

public class SmsService : ISmsService
{
    private readonly string? _phoneNumber;
    private readonly bool _configured;

    public SmsService(IConfiguration configuration)
    {
        var accountSid = configuration["Twilio:AccountSid"];
        var authToken = configuration["Twilio:AuthToken"];

        _phoneNumber = configuration["Twilio:PhoneNumber"];

        // Twilio keys are optional on a developer machine; only initialise when they are set.
        _configured = !string.IsNullOrWhiteSpace(accountSid)
                      && !string.IsNullOrWhiteSpace(authToken)
                      && !string.IsNullOrWhiteSpace(_phoneNumber);
        if (_configured)
            TwilioClient.Init(accountSid, authToken);
    }

    public async Task SendSmsAsync(string to, string message)
    {
        if (!_configured)
            throw new InvalidOperationException("SMS is not configured (Twilio:AccountSid, AuthToken and PhoneNumber).");

        await MessageResource.CreateAsync(
            body: message,
            from: new PhoneNumber(_phoneNumber!),
            to: new PhoneNumber(to)
        );
    }
}
