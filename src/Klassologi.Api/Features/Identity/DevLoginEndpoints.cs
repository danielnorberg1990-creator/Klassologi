using System.Security.Claims;
using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;

namespace Klassologi.Api.Features.Identity;

/// <summary>
/// UC-04/UC-05, tillfällig utvecklingslösning: inloggning med e-postadress i utvecklingsmiljön.
/// Egen, permanent autentiseringsmekanism är ej beslutad (Q2) – denna endpoint finns endast
/// när ASPNETCORE_ENVIRONMENT=Development och ska ersättas när inloggningen bestäms.
/// </summary>
public static class DevLoginEndpoints
{
    public static IEndpointRouteBuilder MapDevLogin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/dev/login", (DevLoginRequest request, HttpContext ctx, Db db, CancellationToken ct) =>
            Login(request, ctx, db, ct)).WithName("DevLogin");
        Func<HttpContext, Task<IResult>> logout = async ctx =>
        {
            await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        };
        app.MapPost("/api/dev/logout", logout).WithName("DevLogout");
        return app;
    }

    static async Task<IResult> Login(DevLoginRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var env = ctx.RequestServices.GetRequiredService<IWebHostEnvironment>();
        if (env.EnvironmentName != "Development")
            return Results.NotFound();
        if (string.IsNullOrWhiteSpace(request.Email))
            return Results.BadRequest(new { error = "E-postadressen får inte vara tom." });
        var email = request.Email.Trim();
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? email.Split('@')[0]
            : request.DisplayName.Trim();
        if (displayName.Length > IdentityEndpoints.DisplayNameMaxLength)
            return Results.BadRequest(new { error = $"Visningsnamnet får vara högst {IdentityEndpoints.DisplayNameMaxLength} tecken." });

        var normalizedEmail = email.ToUpperInvariant();
        await using var connection = db.CreateConnection();
        long userId;
        string storedEmail;
        var existing = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition("""
            SELECT id, email
            FROM users
            WHERE normalized_email = @normalizedEmail
            """, new { normalizedEmail }, cancellationToken: ct));
        if (existing is not null)
        {
            userId = existing.Id;
            storedEmail = existing.Email;
        }
        else
        {
            userId = await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
                INSERT INTO users (normalized_email, email, display_name, created_at)
                VALUES (@normalizedEmail, @email, @displayName, UTC_TIMESTAMP(6))
                """, new { normalizedEmail, email, displayName }, cancellationToken: ct));
            storedEmail = email;
        }

        var claims = new List<Claim>
        {
            new(UserClaims.UserId, userId.ToString()),
            new(UserClaims.Email, storedEmail),
            new(UserClaims.DisplayName, displayName),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
        return Results.Ok(new { userId, email = storedEmail, displayName });
    }

    public sealed record DevLoginRequest(string? Email, string? DisplayName);
    internal sealed record UserRow(long Id, string Email);
}