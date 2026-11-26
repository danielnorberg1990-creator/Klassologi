using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;

namespace Klassologi.Api.Features.Posts;

public static partial class PostsEndpoints
{
    static IResult NotAllowed()
        => Results.Json(new { error = "Du har inte behörighet att göra det." }, statusCode: StatusCodes.Status403Forbidden);

    static IResult? ValidatePost(string? title, string? body)
    {
        if (string.IsNullOrWhiteSpace(title)) return Results.BadRequest(new { error = "Titeln får inte vara tom." });
        if (string.IsNullOrWhiteSpace(body)) return Results.BadRequest(new { error = "Inlägget får inte vara tomt." });
        title = title.Trim();
        body = body.Trim();
        if (title.Length > TitleMaxLength)
            return Results.BadRequest(new { error = $"Titeln får vara högst {TitleMaxLength} tecken." });
        if (body.Length > PostBodyMaxLength)
            return Results.BadRequest(new { error = $"Inlägget får vara högst {PostBodyMaxLength} tecken." });
        return null;
    }

    // UC-08: Publicera inlägg. Antagande A3 (Q10): bara lärare och administratör.
    static async Task<IResult> CreatePost(long classId, CreatePostRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;
        if (!RoleRules.CanPublishPost(role)) return NotAllowed();
        if (ValidatePost(request.Title, request.Body) is { } validationError) return validationError;

        await using var connection = db.CreateConnection();
        var id = await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO posts (class_id, author_user_id, title, body, created_at, updated_at)
            VALUES (@classId, @userId, @title, @body, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))
            """, new { classId, userId = identity.UserId, title = request.Title!.Trim(), body = request.Body!.Trim() }, cancellationToken: ct));
        return Results.Created($"/api/classes/{classId}/posts/{id}", new { id });
    }

    // UC-10: Redigera eget inlägg (även personal, UC-12).
    static async Task<IResult> UpdatePost(long classId, long postId, UpdatePostRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;
        if (ValidatePost(request.Title, request.Body) is { } validationError) return validationError;

        await using var connection = db.CreateConnection();
        var post = await GetPostRowAsync(connection, classId, postId, ct);
        if (post is null || post.DeletedAt is not null)
            return Results.NotFound(new { error = "Inlägget hittades inte." });
        if (post.AuthorUserId != identity.UserId && !RoleRules.CanModerate(role))
            return NotAllowed();

        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE posts
            SET title = @title, body = @body, updated_at = UTC_TIMESTAMP(6)
            WHERE id = @postId AND class_id = @classId
            """, new { classId, postId, title = request.Title!.Trim(), body = request.Body!.Trim() }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Inlägget hittades inte." }) : Results.NoContent();
    }

    // UC-10/UC-12: Ta bort inlägg (mjuk borttagning). Författaren eller personal.
    static async Task<IResult> DeletePost(long classId, long postId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;

        await using var connection = db.CreateConnection();
        var post = await GetPostRowAsync(connection, classId, postId, ct);
        if (post is null)
            return Results.NotFound(new { error = "Inlägget hittades inte." });
        if (post.AuthorUserId != identity.UserId && !RoleRules.CanModerate(role))
            return NotAllowed();

        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE posts
            SET deleted_at = UTC_TIMESTAMP(6)
            WHERE id = @postId AND class_id = @classId AND deleted_at IS NULL
            """, new { classId, postId }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Inlägget hittades inte." }) : Results.NoContent();
    }
}