using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;

namespace Klassologi.Api.Features.Posts;

public static partial class PostsEndpoints
{
    // UC-09: Inlägget med kommentarer. Borttagna kommentarer döljs; borttagna inlägg visas
    // endast för författaren och personal (UC-12: moderering ska kunna auditeras).
    static async Task<IResult> GetPost(long classId, long postId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;

        await using var connection = db.CreateConnection();
        var post = await GetPostRowAsync(connection, classId, postId, ct);
        if (post is null)
            return Results.NotFound(new { error = "Inlägget hittades inte." });
        if (post.DeletedAt is not null && post.AuthorUserId != identity.UserId && !RoleRules.CanModerate(role))
            return Results.NotFound(new { error = "Inlägget hittades inte." });

        var comments = (await connection.QueryAsync<CommentRow>(new CommandDefinition("""
            SELECT c.id, c.post_id, c.author_user_id, u.display_name AS author_name,
                   c.body, c.created_at, c.updated_at, c.deleted_at
            FROM post_comments c
            JOIN users u ON u.id = c.author_user_id
            WHERE c.post_id = @postId AND c.deleted_at IS NULL
            ORDER BY c.created_at
            """, new { postId }, cancellationToken: ct))).ToList();

        var reactions = (await GetReactionsByPostAsync(connection, [postId], ct))
            .GetValueOrDefault(postId, System.Array.Empty<ReactionCountDto>());
        var myReactions = await GetMyReactionsAsync(connection, postId, identity.UserId, ct);

        var isAuthor = post.AuthorUserId == identity.UserId;
        var isStaff = RoleRules.CanModerate(role);
        return Results.Ok(new PostDto(
            post.Id, post.Title, post.Body, post.AuthorUserId, post.AuthorName,
            post.CreatedAt, post.UpdatedAt, reactions, myReactions,
            comments.Select(c => new CommentDto(
                c.Id, c.AuthorUserId, c.AuthorName, c.Body, c.CreatedAt, c.UpdatedAt,
                c.AuthorUserId == identity.UserId || isStaff)).ToList(),
            isAuthor || isStaff, isAuthor || isStaff));
    }
}