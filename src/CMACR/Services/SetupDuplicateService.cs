using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMACR.Models;

namespace CMACR.Services;

public static class SetupDuplicateService
{
    public static IReadOnlyList<SetupEntry> FindConfirmedDuplicates(IEnumerable<SetupEntry> source)
    {
        var seen = new Dictionary<(string Car, string Name, string Stage, string Surface, string Version, string Content), SetupEntry>();
        var duplicates = new List<SetupEntry>();
        foreach (var item in source.Where(x => x.Origin == SetupOrigin.CmLibrary).OrderBy(x => x.DateAdded))
        {
            var content = ContentFingerprint(item.RawJson);
            if (content is null) continue;
            var key = (Normalize(item.CarName), Normalize(item.Name), Normalize(item.Stage), Normalize(item.Surface), Normalize(item.GameVersion), content);
            if (!seen.TryAdd(key, item)) duplicates.Add(item);
        }
        return duplicates;
    }

    static string Normalize(string value) => (value ?? "").Trim().ToUpperInvariant();

    static string? ContentFingerprint(string raw)
    {
        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            if (root.TryGetProperty("TemplateDataBase64", out var payload) && payload.ValueKind == JsonValueKind.String)
            {
                try { return "payload:" + Convert.ToHexString(SHA256.HashData(Convert.FromBase64String(payload.GetString() ?? ""))); }
                catch (FormatException) { return null; }
            }
            if (!root.TryGetProperty("Properties", out var properties) || properties.ValueKind != JsonValueKind.Object || !properties.EnumerateObject().Any()) return null;
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream)) WriteCanonical(writer, properties);
            return "properties:" + Convert.ToHexString(SHA256.HashData(stream.ToArray()));
        }
        catch { return null; }
    }

    static void WriteCanonical(Utf8JsonWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in value.EnumerateObject().OrderBy(x => x.Name, StringComparer.Ordinal)) { writer.WritePropertyName(property.Name); WriteCanonical(writer, property.Value); }
                writer.WriteEndObject(); break;
            case JsonValueKind.Array:
                writer.WriteStartArray(); foreach (var item in value.EnumerateArray()) WriteCanonical(writer, item); writer.WriteEndArray(); break;
            case JsonValueKind.String: writer.WriteStringValue(value.GetString()); break;
            case JsonValueKind.Number: writer.WriteRawValue(value.GetRawText()); break;
            case JsonValueKind.True: writer.WriteBooleanValue(true); break;
            case JsonValueKind.False: writer.WriteBooleanValue(false); break;
            default: writer.WriteNullValue(); break;
        }
    }
}
