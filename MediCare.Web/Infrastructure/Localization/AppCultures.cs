using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace MediCare.Web.Infrastructure.Localization;

/// <summary>
/// English (default) and Arabic.
///
/// Only the UI culture (texts, right-to-left) switches. The formatting culture stays en-US for everyone:
/// the plain "ar" culture uses the Hijri calendar, and Arabic cultures use "٫" as the decimal separator,
/// which would break dates and fees posted by forms. So numbers and dates are always parsed the same way.
/// </summary>
public static class AppCultures
{
    public const string English = "en-US";
    public const string Arabic = "ar-EG";

    public static readonly CultureInfo[] UiCultures = [new(English), new(Arabic)];
    public static readonly CultureInfo[] FormatCultures = [new(English)];

    public static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
    public static string Lang => IsArabic ? "ar" : "en";
    public static string Dir => IsArabic ? "rtl" : "ltr";

    /// <summary>For showing dates (day / month names, AM-PM) in the current language. Display only, never parsing.</summary>
    public static CultureInfo Display => CultureInfo.CurrentUICulture;

    /// <summary>Cookie value for the chosen language (formatting culture always English).</summary>
    public static string CookieValue(string uiCulture)
        => CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(English, uiCulture));
}
