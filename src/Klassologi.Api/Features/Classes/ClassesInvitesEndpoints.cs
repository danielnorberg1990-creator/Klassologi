using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using MySqlConnector;

namespace Klassologi.Api.Features.Classes;

public static partial class ClassesEndpoints
{
    // UC-02: Skapa inbjudan (bjuder in med e-postadress + roll).
    static async Task<IResult> Invite(long classId, InviteRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanInvite, ct) is { } failure) return failure;
        if (string.IsNullOrWhiteSpace(request.Email))
            return Results.BadRequest(new { error = "E-postadressen får inte vara tom." });
        var email = request.Email.Trim();
        if (email.Length > 255)
            return Results.BadRequest(new { error = "E-postadressen är för lång." });

        await using var connection = db.CreateConnection();
        var normalizedEmail = NormalizeEmail(email);
        if (await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
            SELECT COUNT(*) FROM users WHERE normalized_email = @normalizedEmail
            """, new { normalizedEmail }, cancellationToken: ct)) > 0)
        {
            return Results.BadRequest(new { error = "Användaren finns redan. Lägg till dem direkt som medlem." });
        }
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO class_invites (class_id, email, normalized_email, role, created_by_user_id, created_at)
                VALUES (@classId, @email, @normalizedEmail, @role, @userId, UTC_TIMESTAMP(6))
                """, new { classId, email, normalizedEmail, role = request.Role.ToDbValue(), userId = identity.UserId }, cancellationToken: ct));
            return Results.Created($"/api/classes/{classId}/invites", new { });
        }
        catch (MySqlException e) when (e.Number == 1062)
        {
            return Results.Conflict(new { error = $"En inbjudan till '{email}' finns redan i klassen." });
        }
    }

    // UC-02: Se klassens inbjudningar.
    static async Task<IResult> GetInvites(long classId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanInvite, ct) is { } failure) return failure;
        await using var connection = db.CreateConnection();
        var invites = (await connection.QueryAsync<InviteRow>(new CommandDefinition("""
            SELECT id, email, role, created_at
            FROM class_invites
            WHERE class_id = @classId
            ORDER BY created_at
            """, new { classId }, cancellationToken: ct))).ToList();
        return Results.Ok(invites.Select(ToInviteDto));
    }

    // UC-02: Ångra en inbjudan.
    static async Task<IResult> RevokeInvite(long classId, long inviteId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanInvite, ct) is { } failure) return failure;
        await using var connection = db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM class_invites
            WHERE id = @inviteId AND class_id = @classId
            """, new { classId, inviteId }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Inbjudan finns inte." }) : Results.NoContent();
    }
}