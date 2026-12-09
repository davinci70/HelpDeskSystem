namespace HelpDesk.Application.Common.Extensions;

public static class CurrentUserExtensions
{
    public static bool IsInRole(this ICurrentUserService currentUser, UserRole role)
    {
        return Enum.TryParse<UserRole>(currentUser.Role, ignoreCase: true, out var current)
            && current == role;
    }
}
