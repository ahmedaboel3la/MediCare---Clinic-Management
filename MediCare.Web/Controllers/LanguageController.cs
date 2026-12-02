using MediCare.Web.Infrastructure.Localization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

/// <summary>The English / العربية switch: saves the choice in a cookie for a year and goes back.</summary>
public class LanguageController : Controller
{
    // GET /Language/Set?lang=ar&returnUrl=/Doctors
    [HttpGet]
    public IActionResult Set(string lang, string? returnUrl)
    {
        var culture = lang == "ar" ? AppCultures.Arabic : AppCultures.English;

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            AppCultures.CookieValue(culture),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax });

        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
