using Dapper;
using Klassologi.Api.Auth;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;
using MySqlConnector;

namespace Klassologi.Api.Features.Posts;

/// <summary>
/// Anslagstavlan: inlägg (UC-08–UC-10), kommentarer och reaktioner (UC-11), moderering
/// (UC-12). Delat i partial-filer; gemensamma helper-metoder och DTO:er ligger här.
/// </summary>
public static partial class PostsEndpoints
{
    // Längdgränser. Arbetsantagande: specifikationen anger inga gränser.
    public const int TitleMaxLength = 200;
    public const int PostBodyMaxLength = 50_000;
    public const int CommentBodyMaxLength = 20_000;

    /// <summary>Krav på inloggning + medlemskap i klassen. Returnerar felresultat eller rollen.</summary>
    internal static async Task<(IResult? Failure, ClassRole Role)> RequireRoleAsync(Db db, long classId, long userId, CancellationToken ct)
    {
        var connection = db.CreateConnection();
        try
        {
            if (!await ClassesEndpoints.ClassExistsAsync(connection, classId, ct))
                return (ClassesEndpoints.ClassNotFound(), default);
            var role = await ClassAccess.GetRoleAsync(connection, classId, userId, ct);
            if (role is null) return (ClassesEndpoints.NotMember(), default);
            return (null, role.Value);
        }
        finally
        {
            connection.Dispose();
        }
    }

    internal static async Task<PostRow?> GetPostRowAsync(MySqlConnection connection, long classId, long postId, CancellationToken ct)
        => await connection.QuerySingleOrDefaultAsync<PostRow>(new CommandDefinition("""
            SELECT p.id, p.class_id, p.author_user_id, u.display_name AS author_name,
                   p.title, p.body, p.created_at, p.updated_at, p.deleted_at
            FROM posts p
            JOIN users u ON u.id = p.author_user_id
            WHERE p.id = @postId AND p.class_id = @classId
            """, new { classId, postId }, cancellationToken: ct));

    internal static async Task<IReadOnlyDictionary<long, IReadOnlyList<ReactionCountDto>>> GetReactionsByPostAsync(
        MySqlConnection connection, IReadOnlyList<long> postIds, CancellationToken ct)
    {
        if (postIds.Count == 0) return new Dictionary<long, IReadOnlyList<ReactionCountDto>>();
        var counts = (await connection.QueryAsync<ReactionCountRow>(new CommandDefinition("""
            SELECT post_id, reaction, COUNT(*) AS count
            FROM post_reactions
            WHERE post_id IN (@postIds)
            GROUP BY post_id, reaction
            ORDER BY reaction
            """, new { postIds }, cancellationToken: ct))).ToList();
        return counts
            .GroupBy(r => r.PostId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ReactionCountDto>)g.Select(r => new ReactionCountDto(r.Reaction, r.Count)).ToList());
    }

    internal static async Task<IReadOnlyList<string>> GetMyReactionsAsync(MySqlConnection connection, long postId, long userId, CancellationToken ct)
        => (await connection.QueryAsync<string>(new CommandDefinition("""
            SELECT reaction
            FROM post_reactions
            WHERE post_id = @postId AND user_id = @userId
            """, new { postId, userId }, cancellationToken: ct))).ToList();

    // --- DTO:er (svar) ---

    public sealed record PostListItemDto(
        long Id, string Title, long AuthorId, string AuthorName, DateTime CreatedAt,
        int CommentCount, IReadOnlyList<ReactionCountDto> Reactions, bool CanEdit);

    public sealed record PostDto(
        long Id, string Title, string Body, long AuthorId, string AuthorName,
        DateTime CreatedAt, DateTime UpdatedAt, IReadOnlyList<ReactionCountDto> Reactions,
        IReadOnlyList<string> MyReactions, IReadOnlyList<CommentDto> Comments, bool CanEdit, bool CanDelete);

    public sealed record CommentDto(
        long Id, long AuthorId, string AuthorName, string Body,
        DateTime CreatedAt, DateTime UpdatedAt, bool CanEdit);

    public sealed record ReactionCountDto(string Reaction, int Count);

    // --- Anfrågetyper (request body) ---

    public sealed record CreatePostRequest(string? Title, string? Body);
    public sealed record UpdatePostRequest(string? Title, string? Body);
    public sealed record AddCommentRequest(string? Body);
    public sealed record UpdateCommentRequest(string? Body);
    public sealed record SetReactionRequest(string? Reaction);

    // --- Radtyper (databasmappning) ---

    internal sealed record PostRow(
        long Id, long ClassId, long AuthorUserId, string AuthorName,
        string Title, string Body, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

    internal sealed record CommentRow(
        long Id, long PostId, long AuthorUserId, string AuthorName,
        string Body, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

    internal sealed record ReactionCountRow(long PostId, string Reaction, int Count);
    internal sealed record CommentCountRow(long PostId, int Count);
}