using System.Security.Claims;

namespace Klassologi.Api.Auth;

/// <summary>
/// Den inloggade användarens identitet, läst ur cookieclaims.
/// Claims-formatet är det interna kontraktet som autentiseringsmekanismen (Q2) ska uppfylla.
/// </summary>
public readonly record struct UserIdentity(long UserId, string Email, string DisplayName);

/// <summary>Claim-namn som autentiseringsmekanismen ska sätta.</summary>
public static class UserClaims
{
    public const string UserId = "klassologi.user_id";
    public const string Email = "email";
    public const string DisplayName = "klassologi.display_name";
}

public static class UserIdentityExtensions
{
    public static UserIdentity? From(this ClaimsPrincipal principal)
    {
        if (principal is null) return null;
        if (!long.TryParse(principal.FindFirstValue(UserClaims.UserId), out var userId)) return null;
        return new UserIdentity(
            userId,
            principal.FindFirstValue(UserClaims.Email) ?? string.Empty,
            principal.FindFirstValue(UserClaims.DisplayName) ?? string.Empty);
    }

    /// <summary>Kravet att anroparen är inloggad. Kastas <see cref="UnauthorizedAccessException"/> annars (→ 401).</summary>
    public static UserIdentity RequireIdentity(this HttpContext httpContext)
        => httpContext.User.From()
            ?? throw new UnauthorizedAccessException("Ingen inloggad användare.");
}