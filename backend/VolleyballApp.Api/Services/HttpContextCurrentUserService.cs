using System.Security.Claims;
using VolleyballApp.Application.Common;

namespace VolleyballApp.Api.Services;

public sealed class HttpContextCurrentUserService(
    IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public string UserId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    return userId;
                }
            }

            throw new InvalidOperationException("A signed-in user is required.");
        }
    }
}
