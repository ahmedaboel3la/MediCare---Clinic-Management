namespace MediCare.Services.Interfaces;

/// <summary>
/// The signed-in user of the current request, for services that need to know "who did this"
/// (e.g. who cancelled an appointment). Implemented in MediCare.Web from HttpContext,
/// so the Services layer doesn't depend on ASP.NET.
/// </summary>
public interface ICurrentUser
{
    /// <summary>AspNetUsers.Id, or null when nobody is signed in (e.g. a background job).</summary>
    string? UserId { get; }
}
