using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;
using MySqlConnector;

namespace Klassologi.Api.Features.Posts;

public static partial class PostsEndpoints
{
    // UC-11: Kommentera. Alla klassmedlemmar (arbetsantagande A3, Q10).
    static async Task<IResult> AddComment(long classId, long postId, AddCommentRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;
        if (!RoleRules.CanComment(role))
            return Results.Json(new { error = "Du kan inte kommentera." }, statusCode: StatusCodes.Status403Forbidden);
        if (string.IsNullOrWhiteSpace(request.Body))
            return Results.BadRequest(new { error = "Kommentaren får inte vara tom." });
        var body = request.Body.Trim();
        if (body.Length > CommentBodyMaxLength)
            return Results.BadRequest(new { error = $"Kommentaren får vara högst {CommentBodyMaxLength} tecken." });

        await using var connection = db.CreateConnection();
        var post = await GetPostRowAsync(connection, classId, postId, ct);
        if (post is null || post.DeletedAt is not null)
            return Results.NotFound(new { error = "Inlägget hittades inte." });

        var id = await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO post_comments (post_id, author_user_id, body, created_at, updated_at)
            VALUES (@postId, @userId, @body, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))
            """, new { postId, userId = identity.UserId, body }, cancellationToken: ct));
        return Results.Created($"/api/classes/{classId}/posts/{postId}/comments/{id}", new { id });
    }

    // UC-11: Redigera egen kommentar.
    static async Task<IResult> UpdateComment(long classId, long postId, long commentId, UpdateCommentRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, _) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;
        if (string.IsNullOrWhiteSpace(request.Body))
            return Results.BadRequest(new { error = "Kommentaren får inte vara tom." });
        var body = request.Body.Trim();
        if (body.Length > CommentBodyMaxLength)
            return Results.BadRequest(new { error = $"Kommentaren får vara högst {CommentBodyMaxLength} tecken." });

        await using var connection = db.CreateConnection();
        var comment = await GetCommentRowAsync(connection, classId, postId, commentId, ct);
        if (comment is null)
            return Results.NotFound(new { error = "Kommentaren hittades inte." });
        if (comment.AuthorUserId != identity.UserId)
            return Results.Json(new { error = "Du kan bara redigera egna kommentarer." }, statusCode: StatusCodes.Status403Forbidden);

        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE post_comments
            SET body = @body, updated_at = UTC_TIMESTAMP(6)
            WHERE id = @commentId AND post_id = @postId
            """, new { commentId, postId, body }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Kommentaren hittades inte." }) : Results.NoContent();
    }

    // UC-11/UC-12: Ta bort kommentar (mjuk borttagning). Författaren eller personal.
    static async Task<IResult> DeleteComment(long classId, long postId, long commentId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;

        await using var connection = db.CreateConnection();
        var comment = await GetCommentRowAsync(connection, classId, postId, commentId, ct);
        if (comment is null)
            return Results.NotFound(new { error = "Kommentaren hittades inte." });
        if (comment.AuthorUserId != identity.UserId && !RoleRules.CanModerate(role))
            return Results.Json(new { error = "Du kan bara ta bort egna kommentarer." }, statusCode: StatusCodes.Status403Forbidden);

        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE post_comments
            SET deleted_at = UTC_TIMESTAMP(6)
            WHERE id = @commentId AND post_id = @postId AND deleted_at IS NULL
            """, new { commentId, postId }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Kommentaren hittades inte." }) : Results.NoContent();
    }

    internal static async Task<CommentRow?> GetCommentRowAsync(MySqlConnection connection, long classId, long postId, long commentId, CancellationToken ct)
        => await connection.QuerySingleOrDefaultAsync<CommentRow>(new CommandDefinition("""
            SELECT c.id, c.post_id, c.author_user_id, u.display_name AS author_name,
                   c.body, c.created_at, c.updated_at, c.deleted_at
            FROM post_comments c
            JOIN users u ON u.id = c.author_user_id
            WHERE c.id = @commentId AND c.post_id = @postId AND c.deleted_at IS NULL
              AND EXISTS (SELECT 1 FROM posts p WHERE p.id = c.post_id AND p.class_id = @classId)
            """, new { classId, postId, commentId }, cancellationToken: ct));
}