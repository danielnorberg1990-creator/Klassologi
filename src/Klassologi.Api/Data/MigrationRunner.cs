using System.Reflection;
using Dapper;
using MySqlConnector;

namespace Klassologi.Api.Data;

/// <summary>
/// Tillämpar versionerade migreringsskript (Data/Migrations/Sql/*.sql) i filnamnsordning
/// och bokför dem i schema_migrations. MySQL committar DDL implicit (inga transaktions-DLL),
/// så migreringar hålls små (Technology.md: Databas – säkerhetsåtgärder).
/// </summary>
public static class MigrationRunner
{
    private const string TrackingTable = """
        CREATE TABLE IF NOT EXISTS schema_migrations (
            name       VARCHAR(190) NOT NULL,
            applied_at DATETIME(6)  NOT NULL,
            PRIMARY KEY (name)
        ) ENGINE = InnoDB
          CHARACTER SET = utf8mb4
          COLLATE = utf8mb4_0900_ai_ci;
        """;

    public static async Task MigrateAsync(MySqlConnection connection, CancellationToken ct = default)
    {
        await connection.ExecuteAsync(new CommandDefinition(TrackingTable, cancellationToken: ct));

        var applied = new HashSet<string>(
            (await connection.QueryAsync<string>(new CommandDefinition("SELECT name FROM schema_migrations", cancellationToken: ct))),
            StringComparer.Ordinal);

        foreach (var script in ScriptsInOrder(Assembly.GetExecutingAssembly()).Where(s => !applied.Contains(s.Name)))
        {
            await connection.ExecuteAsync(new CommandDefinition(script.Sql, cancellationToken: ct));
            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT INTO schema_migrations (name, applied_at) VALUES (@name, UTC_TIMESTAMP(6))",
                new { name = script.Name },
                cancellationToken: ct));
        }
    }

    /// <summary>Alla inbäddade .sql-skript i den ordning de ska tillämpas.</summary>
    public static IReadOnlyList<(string Name, string Sql)> ScriptsInOrder(Assembly assembly)
    {
        var prefix = $"{assembly.GetName().Name!}.Data.Migrations.Sql.";
        return assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.Ordinal))
            .Select(n => (Name: n[(prefix.Length)..^4], Sql: ReadResource(assembly, n)))
            .OrderBy(s => s.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static string ReadResource(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Inbäddad migrering hittades inte: {resourceName}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}