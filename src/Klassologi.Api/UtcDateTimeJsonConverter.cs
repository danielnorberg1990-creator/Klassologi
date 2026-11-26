using System.Text.Json;
using System.Text.Json.Serialization;

namespace Klassologi.Api;

/// <summary>
/// Alla tidsstämpelar lagras och returneras som UTC (Technology.md). DATETIME-värden
/// från databasen bär inte på tidszon, så de serialiseras alltid med UTC-markör.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetDateTime();

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}