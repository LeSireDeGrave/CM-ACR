using System.Text.Json;
using CMACR.Models;

namespace CMACR.Services;
public static class SetupReader
{
    public static IReadOnlyList<SetupEntry> Read(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path)); // JsonDocument accepts UTF-8 BOM through File.ReadAllText.
        var root = doc.RootElement;
        if (!root.TryGetProperty("Setups", out var setups) || setups.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Le JSON ne contient pas de tableau Setups reconnu.");
        var result = new List<SetupEntry>();
        foreach (var item in setups.EnumerateArray())
        {
            string Get(string key) => item.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            var playerName = Get("PlayerName");
            var exporter = Get("ExportedBy");
            if (string.IsNullOrWhiteSpace(exporter) && root.TryGetProperty("ExportedBy", out var rootExporter)) exporter = rootExporter.GetString() ?? "";
            result.Add(new(Get("CarName"), Get("FriendlyCarName"), Get("UserDefinedName"), string.IsNullOrWhiteSpace(playerName) ? exporter : playerName, Get("Surface"), Get("StageName"), Get("GameVersion"), root.TryGetProperty("ExportedAt", out var date) ? date.ToString() : "", Path.GetFileName(path), item.GetRawText())
            {
                AuthorIsExporter = string.IsNullOrWhiteSpace(playerName) && !string.IsNullOrWhiteSpace(exporter),
                NotebookId = SetupNotebookService.CreateId(Get("CarName"), Get("UserDefinedName"), Get("StageName"), Get("Surface"), Get("GameVersion"), item.GetRawText()),
                SourceRootJson = root.GetRawText()
            });
        }
        foreach (var item in result) SetupNotebookService.Apply(item);
        return result;
    }
}
