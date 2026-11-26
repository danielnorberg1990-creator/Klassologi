using Dapper;
using MySqlConnector;

namespace Klassologi.Api.Features.Classes;

/// <summary>
/// Centraliserad klassmedlemskontroll. Varje klassbunden fråga tar klassens id som uttrycklig
/// parameter och medlemskapet verifieras här (Technology.md: klassavgränsning utan query-filter).
/// </summary>
public static class ClassAccess
{
    /// <summary>Användarens roll i klassen, eller null om användaren inte är medlem.</summary>
    public static async Task<ClassRole?> GetRoleAsync(MySqlConnection db, long classId, long userId, CancellationToken ct)
    {
        var stored = await db.ExecuteScalarAsync<string?>(new CommandDefinition("""
            SELECT role
            FROM class_memberships
            WHERE class_id = @classId AND user_id = @userId
            """, new { classId, userId }, cancellationToken: ct));
        return stored is null ? null : Parse(stored);
    }

    /// <summary>Sant om användaren är klassens enda administratör (skydd mot att låsa ut klassen).</summary>
    public static async Task<bool> IsLastAdminAsync(MySqlConnection db, long classId, long userId, CancellationToken ct)
    {
        var role = await GetRoleAsync(db, classId, userId, ct);
        if (role != ClassRole.Admin) return false;
        var adminCount = await db.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*)
            FROM class_memberships
            WHERE class_id = @classId AND role = 'admin'
            """, new { classId }, cancellationToken: ct));
        return adminCount == 1;
    }

    /// <summary>Läser in ett lagrat rollvärde. Okända värden är en databasinkonsistens och ger fel.</summary>
    public static ClassRole Parse(string stored)
        => ClassRoleExtensions.TryParse(stored, out var role)
            ? role
            : throw new InvalidOperationException($"Okänd roll i databasen: '{stored}'.");
}