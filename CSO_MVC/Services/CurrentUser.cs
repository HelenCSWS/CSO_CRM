using System.Security.Claims;
using CSO_MVC.Models;

namespace CSO_MVC.Services;

public sealed class CurrentUser(IHttpContextAccessor contextAccessor) : ICurrentUser
{
    public AppUser? User
    {
        get
        {
            var principal = contextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true ||
                !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                !int.TryParse(principal.FindFirstValue("user_level_id"), out var levelId) ||
                !int.TryParse(principal.FindFirstValue("province_id"), out var provinceId))
            {
                return null;
            }

            return new AppUser(
                userId,
                principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.Surname),
                levelId,
                provinceId);
        }
    }
}
