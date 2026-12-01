
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services.Implementations;

public class SmsService : ISmsService
{
    private readonly string _phoneNumber;

    public SmsService(IConfiguration configuration)
    {
        var accountSid = configuration["Twilio:AccountSid"];
        var authToken = configuration["Twilio:AuthToken"];

        _phoneNumber = configuration["Twilio:PhoneNumber"];

        TwilioClient.Init(accountSid, authToken);
    }

    public async Task SendSmsAsync(string to, string message)
    {
        await MessageResource.CreateAsync(
            body: message,
            from: new PhoneNumber(_phoneNumber),
            to: new PhoneNumber(to)
        );
    }
}
