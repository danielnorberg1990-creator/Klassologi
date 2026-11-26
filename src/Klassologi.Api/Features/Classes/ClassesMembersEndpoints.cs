using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using MySqlConnector;

namespace Klassologi.Api.Features.Classes;

public static partial class ClassesEndpoints
{
    // UC-02: Se klassens medlemmar.
    static async Task<IResult> GetMembers(long classId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeMemberAsync(db, classId, identity.UserId, ct) is { } failure) return failure;
        await using var connection = db.CreateConnection();
        var members = (await connection.QueryAsync<MemberRow>(new CommandDefinition("""
            SELECT m.user_id, u.display_name, u.email, m.role, m.joined_at
            FROM class_memberships m
            JOIN users u ON u.id = m.user_id
            WHERE m.class_id = @classId
            ORDER BY m.joined_at
            """, new { classId }, cancellationToken: ct))).ToList();
        return Results.Ok(members.Select(m => ToMember(m, identity.UserId)));
    }

    // UC-03: Lägg till befintlig användare i klassen.
    static async Task<IResult> AddMember(long classId, AddMemberRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanAssignRole, ct) is { } failure) return failure;
        if (string.IsNullOrWhiteSpace(request.Email))
            return Results.BadRequest(new { error = "E-postadressen får inte vara tom." });

        await using var connection = db.CreateConnection();
        var target = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition("""
            SELECT id, normalized_email
            FROM users
            WHERE normalized_email = @normalizedEmail
            """, new { normalizedEmail = NormalizeEmail(request.Email!) }, cancellationToken: ct));
        if (target is null)
            return Results.BadRequest(new { error = $"Ingen användare med e-postadressen '{request.Email}' finns." });
        if (target.Id == identity.UserId)
            return Results.BadRequest(new { error = "Du är redan medlem i klassen." });

        try
        {
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO class_memberships (class_id, user_id, role, joined_at)
                VALUES (@classId, @userId, @role, UTC_TIMESTAMP(6))
                """, new { classId, userId = target.Id, role = request.Role.ToDbValue() }, cancellationToken: ct));
        }
        catch (MySqlException e) when (e.Number == 1062)
        {
            return Results.Conflict(new { error = "Användaren är redan medlem i klassen." });
        }
        return Results.NoContent();
    }

    // UC-03: Ändra en medlems roll.
    static async Task<IResult> UpdateMemberRole(long classId, long userId, UpdateMemberRoleRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanAssignRole, ct) is { } failure) return failure;

        await using var connection = db.CreateConnection();
        if (await ClassAccess.GetRoleAsync(connection, classId, userId, ct) is not { } targetRole)
            return Results.NotFound(new { error = "Medlemmen finns inte i klassen." });
        if (userId == identity.UserId && targetRole == ClassRole.Admin &&
            await ClassAccess.IsLastAdminAsync(connection, classId, identity.UserId, ct))
            return Results.BadRequest(new { error = "Klassen måste ha minst en administratör." });

        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE class_memberships
            SET role = @role
            WHERE class_id = @classId AND user_id = @userId
            """, new { classId, userId, role = request.Role.ToDbValue() }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Medlemmen finns inte i klassen." }) : Results.NoContent();
    }

    // UC-04: Ta bort medlem.
    static async Task<IResult> RemoveMember(long classId, long userId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanRemoveMember, ct) is { } failure) return failure;

        await using var connection = db.CreateConnection();
        if (await ClassAccess.GetRoleAsync(connection, classId, userId, ct) is not { } targetRole)
            return Results.NotFound(new { error = "Medlemmen finns inte i klassen." });
        if (userId == identity.UserId && targetRole == ClassRole.Admin &&
            await ClassAccess.IsLastAdminAsync(connection, classId, identity.UserId, ct))
            return Results.BadRequest(new { error = "Klassen måste ha minst en administratör." });

        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM class_memberships
            WHERE class_id = @classId AND user_id = @userId
            """, new { classId, userId }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Medlemmen finns inte i klassen." }) : Results.NoContent();
    }
}