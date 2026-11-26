using Dapper;
using Klassologi.Api.Data;
using MySqlConnector;

namespace Klassologi.Api.Features.Classes;

/// <summary>
/// Gemensamma helper-metoder, DTO:er och radtyper för klass-epänderna.
/// </summary>
public static partial class ClassesEndpoints
{
    // --- Behörighetshandtering (klassavgränsning, se Technology.md) ---

    static async Task<IResult?> AuthorizeMemberAsync(Db db, long classId, long userId, CancellationToken ct)
    {
        var connection = db.CreateConnection();
        try
        {
            if (!await ClassExistsAsync(connection, classId, ct)) return ClassNotFound();
            if (await ClassAccess.GetRoleAsync(connection, classId, userId, ct) is null) return NotMember();
            return null;
        }
        finally
        {
            connection.Dispose();
        }
    }

    static async Task<IResult?> AuthorizeStaffAsync(Db db, long classId, long userId, Func<ClassRole, bool> rule, CancellationToken ct)
    {
        var connection = db.CreateConnection();
        try
        {
            if (!await ClassExistsAsync(connection, classId, ct)) return ClassNotFound();
            var role = await ClassAccess.GetRoleAsync(connection, classId, userId, ct);
            if (role is null || !rule(role.Value)) return NotMember();
            return null;
        }
        finally
        {
            connection.Dispose();
        }
    }

    // --- Normalisering och mappning ---

    internal static async Task<bool> ClassExistsAsync(MySqlConnection connection, long classId, CancellationToken ct)
    {
        var count = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COUNT(*) FROM classes WHERE id = @classId", new { classId }, cancellationToken: ct));
        return count > 0;
    }

    static string NormalizeName(string name) => NormalizeEmail(name);

    static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    internal static IResult ClassNotFound() => Results.NotFound(new { error = "Klassen hittades inte." });
    internal static IResult NotMember() => Results.Json(new { error = "Du är inte medlem i klassen." }, statusCode: StatusCodes.Status403Forbidden);

    static ClassListItemDto ToListItem(ClassListItemRow row)
        => new(row.Id, row.Name, ClassAccess.Parse(row.Role), row.CreatedAt);

    static MemberDto ToMember(MemberRow row, long me)
        => new(row.UserId, row.DisplayName, row.Email, ClassAccess.Parse(row.Role), row.JoinedAt, row.UserId == me);

    static InviteDto ToInviteDto(InviteRow row) => new(row.Id, row.Email, ClassAccess.Parse(row.Role), row.CreatedAt);

    // --- DTO:er (svar) ---

    public sealed record ClassListItemDto(long Id, string Name, ClassRole Role, DateTime CreatedAt);
    public sealed record ClassDetailDto(long Id, string Name, DateTime CreatedAt, IReadOnlyList<MemberDto> Members, IReadOnlyList<InviteDto> Invites);
    public sealed record MemberDto(long UserId, string DisplayName, string Email, ClassRole Role, DateTime JoinedAt, bool IsCurrentUser);
    public sealed record InviteDto(long Id, string Email, ClassRole Role, DateTime CreatedAt);

    // --- Anfrågetyper (request body) ---

    public sealed record CreateClassRequest(string? Name);
    public sealed record UpdateClassRequest(string? Name);
    public sealed record AddMemberRequest(string? Email, ClassRole Role);
    public sealed record UpdateMemberRoleRequest(ClassRole Role);
    public sealed record InviteRequest(string? Email, ClassRole Role);

    // --- Radtyper (databasmappning) ---

    internal sealed record ClassRow(long Id, string Name, long? CreatedByUserId, DateTime CreatedAt);
    internal sealed record ClassListItemRow(long Id, string Name, string Role, DateTime CreatedAt);
    internal sealed record MemberRow(long UserId, string DisplayName, string Email, string Role, DateTime JoinedAt);
    internal sealed record InviteRow(long Id, string Email, string Role, DateTime CreatedAt);
    internal sealed record UserRow(long Id, string NormalizedEmail);
}