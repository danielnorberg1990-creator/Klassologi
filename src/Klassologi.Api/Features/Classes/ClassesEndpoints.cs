using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;

namespace Klassologi.Api.Features.Classes;

/// <summary>
/// Klasser: skapa (UC-01), se (UC-04), medlemskap (UC-02–UC-05, UC-07), inbjudningar (UC-02).
/// Delat i partial-filer: ClassesEndpoints, ClassesCreateEndpoints, ClassesMembersEndpoints,
/// ClassesInvitesEndpoints. Gemensamma helper-metoder och DTO:er ligger i ClassSupport.cs.
/// </summary>
public static partial class ClassesEndpoints
{
    public const int NameMaxLength = 100;

    public static IEndpointRouteBuilder MapClasses(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/classes", GetClasses).WithName("GetClasses").RequireAuthorization();
        app.MapGet("/api/classes/{classId:long}", GetClass).WithName("GetClass").RequireAuthorization();
        app.MapPost("/api/classes", CreateClass).WithName("CreateClass").RequireAuthorization();
        app.MapPatch("/api/classes/{classId:long}", UpdateClass).WithName("UpdateClass").RequireAuthorization();
        app.MapDelete("/api/classes/{classId:long}", DeleteClass).WithName("DeleteClass").RequireAuthorization();

        app.MapGet("/api/classes/{classId:long}/members", GetMembers).WithName("GetMembers").RequireAuthorization();
        app.MapPost("/api/classes/{classId:long}/members", AddMember).WithName("AddMember").RequireAuthorization();
        app.MapPatch("/api/classes/{classId:long}/members/{userId:long}", UpdateMemberRole).WithName("UpdateMemberRole").RequireAuthorization();
        app.MapDelete("/api/classes/{classId:long}/members/{userId:long}", RemoveMember).WithName("RemoveMember").RequireAuthorization();

        app.MapPost("/api/classes/{classId:long}/invites", Invite).WithName("Invite").RequireAuthorization();
        app.MapGet("/api/classes/{classId:long}/invites", GetInvites).WithName("GetInvites").RequireAuthorization();
        app.MapDelete("/api/classes/{classId:long}/invites/{inviteId:long}", RevokeInvite).WithName("RevokeInvite").RequireAuthorization();
        return app;
    }

    // UC-01: Användare ser alla klasser hon är medlem i, med sin roll.
    static async Task<IResult> GetClasses(HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        await using var connection = db.CreateConnection();
        var classes = (await connection.QueryAsync<ClassListItemRow>(new CommandDefinition("""
            SELECT c.id, c.name, m.role, c.created_at
            FROM class_memberships m
            JOIN classes c ON c.id = m.class_id
            WHERE m.user_id = @userId
            ORDER BY c.name
            """, new { userId = identity.UserId }, cancellationToken: ct))).ToList();
        return Results.Ok(classes.Select(ToListItem));
    }

    // UC-04: Klassens grunddata, medlemslista och (för personal) inbjudningar.
    static async Task<IResult> GetClass(long classId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        await using var connection = db.CreateConnection();
        if (!await ClassExistsAsync(connection, classId, ct)) return ClassNotFound();

        var cls = await connection.QuerySingleAsync<ClassRow>(new CommandDefinition("""
            SELECT id, name, created_by_user_id, created_at
            FROM classes
            WHERE id = @classId
            """, new { classId }, cancellationToken: ct));

        var role = await ClassAccess.GetRoleAsync(connection, classId, identity.UserId, ct);
        if (role is null) return NotMember();

        var members = (await connection.QueryAsync<MemberRow>(new CommandDefinition("""
            SELECT m.user_id, u.display_name, u.email, m.role, m.joined_at
            FROM class_memberships m
            JOIN users u ON u.id = m.user_id
            WHERE m.class_id = @classId
            ORDER BY m.joined_at
            """, new { classId }, cancellationToken: ct))).ToList();

        var invites = RoleRules.CanInvite(role.Value)
            ? (await connection.QueryAsync<InviteRow>(new CommandDefinition("""
                SELECT id, email, role, created_at
                FROM class_invites
                WHERE class_id = @classId
                ORDER BY created_at
                """, new { classId }, cancellationToken: ct))).ToList()
            : [];

        return Results.Ok(new ClassDetailDto(cls.Id, cls.Name, cls.CreatedAt,
            members.Select(m => ToMember(m, identity.UserId)).ToList(),
            invites.Select(ToInviteDto).ToList()));
    }
}