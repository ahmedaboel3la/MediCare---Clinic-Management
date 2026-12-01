using System.Security.Claims;
using MediCare.Services.Interfaces;

namespace MediCare.Web.Infrastructure;

/// <summary>ICurrentUser for web requests: reads the user id from the Identity cookie.</summary>
public class HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string? UserId => httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
