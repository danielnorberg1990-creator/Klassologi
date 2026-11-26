using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using MySqlConnector;

namespace Klassologi.Api.Features.Classes;

public static partial class ClassesEndpoints
{
    // UC-01: Skapa klass. Skaparen blir administratör (arbetsantagande A1).
    static async Task<IResult> CreateClass(CreateClassRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (string.IsNullOrWhiteSpace(request.Name))
            return Results.BadRequest(new { error = "Klassnamnet får inte vara tomt." });
        var name = request.Name.Trim();
        if (name.Length > NameMaxLength)
            return Results.BadRequest(new { error = $"Klassnamnet får vara högst {NameMaxLength} tecken." });

        await using var connection = db.CreateConnection();
        try
        {
            var classId = await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
                INSERT INTO classes (name, normalized_name, created_by_user_id, created_at)
                VALUES (@name, @normalizedName, @userId, UTC_TIMESTAMP(6))
                """, new { name, normalizedName = NormalizeName(name), userId = identity.UserId }, cancellationToken: ct));
            await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO class_memberships (class_id, user_id, role, joined_at)
                VALUES (@classId, @userId, 'admin', UTC_TIMESTAMP(6))
                """, new { classId, userId = identity.UserId }, cancellationToken: ct));
            return Results.Created($"/api/classes/{classId}", new { id = classId });
        }
        catch (MySqlException e) when (e.Number == 1062)
        {
            return Results.Conflict(new { error = $"En klass med namnet '{name}' finns redan." });
        }
    }

    // UC-04: Ändra klassnamn.
    static async Task<IResult> UpdateClass(long classId, UpdateClassRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanUpdateName, ct) is { } failure) return failure;
        if (string.IsNullOrWhiteSpace(request.Name))
            return Results.BadRequest(new { error = "Klassnamnet får inte vara tomt." });
        var name = request.Name.Trim();
        if (name.Length > NameMaxLength)
            return Results.BadRequest(new { error = $"Klassnamnet får vara högst {NameMaxLength} tecken." });

        await using var connection = db.CreateConnection();
        try
        {
            var affected = await connection.ExecuteAsync(new CommandDefinition("""
                UPDATE classes
                SET name = @name, normalized_name = @normalizedName
                WHERE id = @classId
                """, new { classId, name, normalizedName = NormalizeName(name) }, cancellationToken: ct));
            return affected == 0 ? ClassNotFound() : Results.NoContent();
        }
        catch (MySqlException e) when (e.Number == 1062)
        {
            return Results.Conflict(new { error = $"En klass med namnet '{name}' finns redan." });
        }
    }

    // UC-05: Ta bort klass.
    static async Task<IResult> DeleteClass(long classId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        if (await AuthorizeStaffAsync(db, classId, identity.UserId, RoleRules.CanDeleteClass, ct) is { } failure) return failure;

        await using var connection = db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM classes WHERE id = @classId", new { classId }, cancellationToken: ct));
        return affected == 0 ? ClassNotFound() : Results.NoContent();
    }
}