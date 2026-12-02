using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Infrastructure.Localization;

/// <summary>
/// The services (Ahmed's AppointmentService, AccountService…) return English messages, some with values inside
/// ("The doctor doesn't work on Friday."). This turns them into the user's language at the Web layer, without
/// changing the services: fixed messages are looked up as they are, the ones with values are matched by pattern.
/// </summary>
public static partial class ServiceMessages
{
    public static string Translate(this IStringLocalizer L, string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return L["Something went wrong. Please try again."];

        Match m;
        if ((m = FollowUp().Match(message)).Success)
            return L["A follow-up needs a completed visit with this doctor in the last {0} days.", m.Groups[1].Value];
        if ((m = CantReschedule().Match(message)).Success)
            return L["A {0} appointment can't be rescheduled.", L[m.Groups[1].Value].Value];
        if ((m = CantCancel().Match(message)).Success)
            return L["A {0} appointment can't be cancelled.", L[m.Groups[1].Value].Value];
        if ((m = DayOff().Match(message)).Success && Enum.TryParse<DayOfWeek>(m.Groups[1].Value, out var day))
            return L["The doctor doesn't work on {0}.", CultureInfo.CurrentUICulture.DateTimeFormat.GetDayName(day)];
        if ((m = OutsideHours().Match(message)).Success)
            return L["This time is outside the doctor's working hours ({0}).", m.Groups[1].Value];

        return L[message];   // fixed message (or unknown: shown as it is)
    }

    [GeneratedRegex(@"^A follow-up needs a completed visit with this doctor in the last (\d+) days\.$")]
    private static partial Regex FollowUp();

    [GeneratedRegex(@"^A (\w+) appointment can't be rescheduled\.$")]
    private static partial Regex CantReschedule();

    [GeneratedRegex(@"^A (\w+) appointment can't be cancelled\.$")]
    private static partial Regex CantCancel();

    [GeneratedRegex(@"^The doctor doesn't work on (\w+)\.$")]
    private static partial Regex DayOff();

    [GeneratedRegex(@"^This time is outside the doctor's working hours \((.+)\)\.$")]
    private static partial Regex OutsideHours();
}
