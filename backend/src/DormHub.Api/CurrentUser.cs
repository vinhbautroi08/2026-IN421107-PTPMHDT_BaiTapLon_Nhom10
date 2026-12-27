using System.Security.Claims;
using DormHub.Application.Shared;

namespace DormHub.Api;

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    // Guid.Empty and "System" are used by background jobs, which have no HTTP request.
    public Guid UserId => Guid.TryParse(User?.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
    public string Role => User?.FindFirstValue("role") ?? "System";
    public Guid? StudentId => Guid.TryParse(User?.FindFirstValue("studentId"), out var id) ? id : null;
}
