using Klassologi.Api.Features.Posts;

namespace Klassologi.Api.Tests;

/// <summary>
/// Reaktionstyperna måste stämma mot CHECK-villkoret i 0002_posts.sql.
/// </summary>
public class ReactionTypeTests
{
    [Theory]
    [InlineData(ReactionType.ThumbsUp, "thumbs_up")]
    [InlineData(ReactionType.Heart, "heart")]
    [InlineData(ReactionType.Party, "party")]
    [InlineData(ReactionType.Thinking, "thinking")]
    [InlineData(ReactionType.Laugh, "laugh")]
    [InlineData(ReactionType.Surprised, "surprised")]
    [InlineData(ReactionType.Sad, "sad")]
    [InlineData(ReactionType.Pray, "pray")]
    public void ToDbValue_MatchesSchemaValues(ReactionType reaction, string expected)
        => Assert.Equal(expected, reaction.ToDbValue());

    [Theory]
    [InlineData("thumbs_up", ReactionType.ThumbsUp)]
    [InlineData("heart", ReactionType.Heart)]
    [InlineData("party", ReactionType.Party)]
    [InlineData("thinking", ReactionType.Thinking)]
    [InlineData("laugh", ReactionType.Laugh)]
    [InlineData("surprised", ReactionType.Surprised)]
    [InlineData("sad", ReactionType.Sad)]
    [InlineData("pray", ReactionType.Pray)]
    public void TryParse_KnownValues(string value, ReactionType expected)
        => Assert.True(ReactionTypeExtensions.TryParse(value, out var reaction) && reaction == expected);

    [Theory]
    [InlineData("THUMBS_UP")]
    [InlineData("love")]
    [InlineData("")]
    public void TryParse_UnknownValues_False(string value)
        => Assert.False(ReactionTypeExtensions.TryParse(value, out _));

    [Theory]
    [InlineData(ReactionType.ThumbsUp)]
    [InlineData(ReactionType.Heart)]
    [InlineData(ReactionType.Party)]
    [InlineData(ReactionType.Thinking)]
    [InlineData(ReactionType.Laugh)]
    [InlineData(ReactionType.Surprised)]
    [InlineData(ReactionType.Sad)]
    [InlineData(ReactionType.Pray)]
    public void RoundTrip(ReactionType reaction)
        => Assert.True(ReactionTypeExtensions.TryParse(reaction.ToDbValue(), out var parsed) && parsed == reaction);
}