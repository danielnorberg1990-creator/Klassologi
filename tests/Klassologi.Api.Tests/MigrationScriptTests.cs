using System.Reflection;
using Klassologi.Api.Data;

namespace Klassologi.Api.Tests;

/// <summary>
/// Migreringsskripten är inbäddade i API-samlingen; ordning och innehåll verifieras här
/// så att en tappad eller felordnad migrering upptäcks utan MySQL.
/// </summary>
public class MigrationScriptTests
{
    private static IReadOnlyList<(string Name, string Sql)> Scripts
        => MigrationRunner.ScriptsInOrder(typeof(MigrationRunner).Assembly);

    [Fact]
    public void Scripts_AreInOrder()
    {
        var names = Scripts.Select(s => s.Name).ToList();
        Assert.Equal(new[] { "0001_initial", "0002_posts" }, names);
    }

    [Fact]
    public void InitialScript_CreatesCoreTables()
    {
        var sql = Scripts.First(s => s.Name == "0001_initial").Sql;
        Assert.Contains("CREATE TABLE users", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE classes", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE class_memberships", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE class_invites", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PostsScript_CreatesBoardTables()
    {
        var sql = Scripts.First(s => s.Name == "0002_posts").Sql;
        Assert.Contains("CREATE TABLE posts", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE post_comments", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE post_reactions", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AllScripts_UseUtf8Mb4()
    {
        Assert.All(Scripts, s => Assert.Contains("utf8mb4", s.Sql, StringComparison.OrdinalIgnoreCase));
    }
}