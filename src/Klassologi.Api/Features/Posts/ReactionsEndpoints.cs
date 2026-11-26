using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;

namespace Klassologi.Api.Features.Posts;

public static partial class PostsEndpoints
{
    // UC-11: Reagera. Klickar man igen tas reaktionen bort (välj/borttag i en åtgärd).
    static async Task<IResult> SetReaction(long classId, long postId, SetReactionRequest request, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, role) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;
        if (!RoleRules.CanComment(role))
            return Results.Json(new { error = "Du kan inte reagera." }, statusCode: StatusCodes.Status403Forbidden);
        if (string.IsNullOrWhiteSpace(request.Reaction) || !ReactionTypeExtensions.TryParse(request.Reaction, out var reaction))
            return Results.BadRequest(new { error = $"Okänd reaktion: '{request.Reaction}'." });

        await using var connection = db.CreateConnection();
        var post = await GetPostRowAsync(connection, classId, postId, ct);
        if (post is null || post.DeletedAt is not null)
            return Results.NotFound(new { error = "Inlägget hittades inte." });

        var dbValue = reaction.ToDbValue();
        var existing = await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
            SELECT COUNT(*)
            FROM post_reactions
            WHERE post_id = @postId AND user_id = @userId AND reaction = @dbValue
            """, new { postId, userId = identity.UserId, dbValue }, cancellationToken: ct));
        var removed = existing > 0;
        await connection.ExecuteAsync(new CommandDefinition(removed
            ? """
              DELETE FROM post_reactions
              WHERE post_id = @postId AND user_id = @userId AND reaction = @dbValue
              """
            : """
              INSERT INTO post_reactions (post_id, user_id, reaction, created_at)
              VALUES (@postId, @userId, @dbValue, UTC_TIMESTAMP(6))
              """, new { postId, userId = identity.UserId, dbValue }, cancellationToken: ct));
        return Results.Ok(new { reaction = dbValue, removed });
    }

    // UC-11: Ta bort en specifik egen reaktion.
    static async Task<IResult> RemoveReaction(long classId, long postId, string reaction, HttpContext ctx, Db db, CancellationToken ct)
    {
        var identity = ctx.RequireIdentity();
        var (failure, _) = await RequireRoleAsync(db, classId, identity.UserId, ct);
        if (failure is not null) return failure;
        if (!ReactionTypeExtensions.TryParse(reaction, out _))
            return Results.BadRequest(new { error = $"Okänd reaktion: '{reaction}'." });

        await using var connection = db.CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM post_reactions
            WHERE post_id = @postId AND user_id = @userId AND reaction = @reaction
            """, new { postId, userId = identity.UserId, reaction }, cancellationToken: ct));
        return affected == 0 ? Results.NotFound(new { error = "Reaktionen fanns inte." }) : Results.NoContent();
    }
}