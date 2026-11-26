using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;

namespace Klassologi.Api.Features.Identity;

/// <summary>
/// UC-06: Hantera egen profil.
/// </summary>
public static class IdentityEndpoints
{
    public const int DisplayNameMaxLength = 100;

    public static IEndpointRouteBuilder MapIdentity(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", GetProfile).WithName("GetProfile").RequireAuthorization();
        app.MapPatch("/api/me", UpdateProfile).WithName("UpdateProfile").RequireAuthorization();
        return app;
    }

    static async Task<IResult> GetProfile(HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        await using var connection = db.CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<ProfileRow>(new CommandDefinition("""
            SELECT id, email, display_name, created_at
            FROM users
            WHERE id = @userId
            """, new { userId = identity.UserId }, cancellationToken: ct));
        return row is null
            ? Results.NotFound(new { error = "Användaren hittades inte." })
            : Results.Ok(new ProfileDto(row.Id, row.Email, row.DisplayName, row.CreatedAt));
    }

    static async Task<IResult> UpdateProfile(UpdateProfileRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (string.IsNullOrWhiteSpace(request.DisplayName))
            return Results.BadRequest(new { error = "Visningsnamn får inte vara tomt." });
        var displayName = request.DisplayName.Trim();
        if (displayName.Length > DisplayNameMaxLength)
            return Results.BadRequest(new { error = $"Visningsnamnet får vara högst {DisplayNameMaxLength} tecken." });

        await using var connection = db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE users
            SET display_name = @displayName
            WHERE id = @userId
            """, new { userId = identity.UserId, displayName }, cancellationToken: ct));
        return affected == 0
            ? Results.NotFound(new { error = "Användaren hittades inte." })
            : Results.NoContent();
    }

    public sealed record UpdateProfileRequest(string? DisplayName);
    public sealed record ProfileDto(long Id, string Email, string DisplayName, DateTime CreatedAt);
    internal sealed record ProfileRow(long Id, string Email, string DisplayName, DateTime CreatedAt);
}