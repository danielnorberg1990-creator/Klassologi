namespace Klassologi.Api.Features.Posts;

/// <summary>
/// Tillgängliga reaktioner. Arbetsantagande: specifikationen anger inte vilka reaktioner
/// som ska finnas (Q10). Värdena matchar CHECK-villkoret i 0002_posts.sql.
/// </summary>
public enum ReactionType
{
    ThumbsUp,
    Heart,
    Party,
    Thinking,
    Laugh,
    Surprised,
    Sad,
    Pray
}

public static class ReactionTypeExtensions
{
    /// <summary>Konverterar till det värde som lagras i databasen.</summary>
    public static string ToDbValue(this ReactionType reaction) => reaction switch
    {
        ReactionType.ThumbsUp => "thumbs_up",
        ReactionType.Heart => "heart",
        ReactionType.Party => "party",
        ReactionType.Thinking => "thinking",
        ReactionType.Laugh => "laugh",
        ReactionType.Surprised => "surprised",
        ReactionType.Sad => "sad",
        ReactionType.Pray => "pray",
        _ => throw new ArgumentOutOfRangeException(nameof(reaction), reaction, "Okänd reaktion.")
    };

    /// <summary>Läser in ett lagrat reaktionsvärde.</summary>
    public static bool TryParse(string value, out ReactionType reaction)
    {
        switch (value)
        {
            case "thumbs_up": reaction = ReactionType.ThumbsUp; return true;
            case "heart": reaction = ReactionType.Heart; return true;
            case "party": reaction = ReactionType.Party; return true;
            case "thinking": reaction = ReactionType.Thinking; return true;
            case "laugh": reaction = ReactionType.Laugh; return true;
            case "surprised": reaction = ReactionType.Surprised; return true;
            case "sad": reaction = ReactionType.Sad; return true;
            case "pray": reaction = ReactionType.Pray; return true;
            default: reaction = default; return false;
        }
    }
}