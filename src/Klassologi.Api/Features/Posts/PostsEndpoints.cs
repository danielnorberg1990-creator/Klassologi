using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;

namespace Klassologi.Api.Features.Posts;

public static partial class PostsEndpoints
{
    public static IEndpointRouteBuilder MapPosts(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/classes/{classId:long}/posts", ListPosts).WithName("ListPosts").RequireAuthorization();
        app.MapGet("/api/classes/{classId:long}/posts/{postId:long}", GetPost).WithName("GetPost").RequireAuthorization();
        app.MapPost("/api/classes/{classId:long}/posts", CreatePost).WithName("CreatePost").RequireAuthorization();
        app.MapPatch("/api/classes/{classId:long}/posts/{postId:long}", UpdatePost).WithName("UpdatePost").RequireAuthorization();
        app.MapDelete("/api/classes/{classId:long}/posts/{postId:long}", DeletePost).WithName("DeletePost").RequireAuthorization();

        app.MapPost("/api/classes/{classId:long}/posts/{postId:long}/comments", AddComment).WithName("AddComment").RequireAuthorization();
        app.MapPatch("/api/classes/{classId:long}/posts/{postId:long}/comments/{commentId:long}", UpdateComment).WithName("UpdateComment").RequireAuthorization();
        app.MapDelete("/api/classes/{classId:long}/posts/{postId:long}/comments/{commentId:long}", DeleteComment).WithName("DeleteComment").RequireAuthorization();

        app.MapPost("/api/classes/{classId:long}/posts/{postId:long}/reactions", SetReaction).WithName("SetReaction").RequireAuthorization();
        app.MapDelete("/api/classes/{classId:long}/posts/{postId:long}/reactions/{reaction}", RemoveReaction).WithName("RemoveReaction").RequireAuthorization();
        return app;
    }

    // UC-09: Läs anslagstavlan. Alla klassmedlemmar; senaste först, borttagna inlägg döljs.
    static async Task<IResult> ListPosts(long classId, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;

        await using var connection = db.CreateConnection();
        var posts = (await connection.QueryAsync<PostRow>(new CommandDefinition("""
            SELECT p.id, p.class_id, p.author_user_id, u.display_name AS author_name,
                   p.title, p.body, p.created_at, p.updated_at, p.deleted_at
            FROM posts p
            JOIN users u ON u.id = p.author_user_id
            WHERE p.class_id = @classId AND p.deleted_at IS NULL
            ORDER BY p.created_at DESC
            """, new { classId }, cancellationToken: ct))).ToList();

        var postIds = posts.Select(p => p.Id).ToList();
        var commentCounts = (await connection.QueryAsync<CommentCountRow>(new CommandDefinition("""
            SELECT post_id, COUNT(*) AS count
            FROM post_comments
            WHERE post_id IN (@postIds) AND deleted_at IS NULL
            GROUP BY post_id
            """, new { postIds }, cancellationToken: ct))).ToDictionary(c => c.PostId, c => c.Count);
        var reactionsByPost = await GetReactionsByPostAsync(connection, postIds, ct);

        var items = posts.Select(p => new PostListItemDto(
            p.Id, p.Title, p.AuthorUserId, p.AuthorName, p.CreatedAt,
            commentCounts.GetValueOrDefault(p.Id, 0),
            reactionsByPost.GetValueOrDefault(p.Id, System.Array.Empty<ReactionCountDto>()),
            p.AuthorUserId == identity.UserId || RoleRules.CanModerate(role))).ToList();
        return Results.Ok(items);
    }
}