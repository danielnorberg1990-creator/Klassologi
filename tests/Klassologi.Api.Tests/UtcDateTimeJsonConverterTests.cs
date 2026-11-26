using System.Text.Json;
using Klassologi.Api;

namespace Klassologi.Api.Tests;

/// <summary>
/// Alla tidsstämpelar ska serialiseras som UTC (Technology.md: "Tid: DATETIME(6) och alltid UTC").
/// </summary>
public class UtcDateTimeJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new UtcDateTimeJsonConverter() }
    };

    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Utc)]
    public void Write_AlwaysProducesUtcMarker(DateTimeKind kind)
    {
        var value = new DateTime(2026, 1, 1, 10, 30, 15, 123, kind);
        var json = JsonSerializer.Serialize(value, Options);
        Assert.Equal("\"2026-01-01T10:30:15.123Z\"", json);
    }

    [Fact]
    public void Read_WritesRoundTrips()
    {
        var value = new DateTime(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);
        var json = JsonSerializer.Serialize(value, Options);
        var parsed = JsonSerializer.Deserialize<DateTime>(json, Options);
        Assert.Equal(value, parsed);
    }
}