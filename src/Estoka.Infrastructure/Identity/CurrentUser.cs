using System.Security.Claims;
using Estoka.Application.Security;

namespace Estoka.Infrastructure.Identity;

/// <summary>
/// Current user of the scope. The Web layer sets the principal both in HTTP requests
/// (middleware) and in Blazor Server circuits (CircuitHandler).
/// </summary>
public sealed class CurrentUser : ICurrentUser
{
    public const string FullNameClaim = "estoka:full_name";
    private ClaimsPrincipal _principal = new(new ClaimsIdentity());

    public ClaimsPrincipal Principal => _principal;

    public void SetPrincipal(ClaimsPrincipal? principal) => _principal = principal ?? new ClaimsPrincipal(new ClaimsIdentity());

    public string? UserId => _principal.FindFirstValue(ClaimTypes.NameIdentifier);

    public string UserName =>
        _principal.FindFirstValue(FullNameClaim)
        ?? _principal.Identity?.Name
        ?? "Sistema";

    public bool IsAuthenticated => _principal.Identity?.IsAuthenticated == true;

    public IReadOnlyCollection<string> Roles =>
        _principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();

    /// <summary>Technical principal for background tasks (seed, demo reset).</summary>
    public static ClaimsPrincipal System(string name = "Sistema") => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, "system"),
        new Claim(ClaimTypes.Name, name),
        new Claim(FullNameClaim, name),
        new Claim(ClaimTypes.Role, Application.Security.Roles.Admin),
    ], "system"));
}
