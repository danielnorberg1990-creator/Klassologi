using MySqlConnector;

namespace Klassologi.Api.Data;

/// <summary>Skapar öppna MySQL-anslutningar från konfigurations sträng.</summary>
public sealed class Db
{
    private readonly string _connectionString;

    public Db(string connectionString) => _connectionString = connectionString;

    public MySqlConnection CreateConnection()
    {
        var connection = new MySqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
}