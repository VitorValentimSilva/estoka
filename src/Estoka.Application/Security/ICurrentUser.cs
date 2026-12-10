using Estoka.Application.Common;

namespace Estoka.Application.Security;

public interface ICurrentUser
{
    string? UserId { get; }
    /// <summary>Name shown in records (movements, audit log).</summary>
    string UserName { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }
}

public static class CurrentUserExtensions
{
    public static bool Can(this ICurrentUser user, Permission permission)
        => user.IsAuthenticated && RolePermissions.Has(user.Roles, permission);

    /// <summary>Authorization in the service layer — we do not trust the screen alone.</summary>
    public static void Demand(this ICurrentUser user, Permission permission)
    {
        if (!user.Can(permission)) throw new ForbiddenException();
    }
}
