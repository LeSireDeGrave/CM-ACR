using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMACR.Models;

namespace CMACR.Services;

/// <summary>Stores pilot annotations separately from both setup JSON payloads and the ACR save.</summary>
public static class SetupNotebookService
{
    public sealed class NoteRecord
    {
        public string Status { get; set; } = "todo";
        public string Note { get; set; } = "";
        public string BestTime { get; set; } = "";
        public string Conditions { get; set; } = "";
        public string DrivingComments { get; set; } = "";
        public bool Favorite { get; set; }
    }

    static readonly object Gate = new();
    static readonly string PathName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "setup-notes.json");
    static Dictionary<string, NoteRecord> records = LoadRecords();

    public static string CreateId(string car, string name, string stage, string surface, string version, string discriminator)
    {
        var source = string.Join("\u001f", car, name, stage, surface, version, discriminator);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    }

    public static void Apply(SetupEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.NotebookId))
            entry.NotebookId = CreateId(entry.CarName, entry.Name, entry.Stage, entry.Surface, entry.GameVersion, entry.RawJson);
        lock (Gate)
        {
            if (!records.TryGetValue(entry.NotebookId, out var record)) return;
            entry.PilotStatus = record.Status;
            entry.PilotNote = record.Note;
            entry.BestTime = record.BestTime;
            entry.Conditions = record.Conditions;
            entry.DrivingComments = record.DrivingComments;
            entry.IsFavorite = record.Favorite;
        }
    }

    public static void Save(SetupEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.NotebookId))
            entry.NotebookId = CreateId(entry.CarName, entry.Name, entry.Stage, entry.Surface, entry.GameVersion, entry.RawJson);
        lock (Gate)
        {
            records[entry.NotebookId] = new NoteRecord { Status = entry.PilotStatus, Note = entry.PilotNote, BestTime = entry.BestTime, Conditions = entry.Conditions, DrivingComments = entry.DrivingComments, Favorite = entry.IsFavorite };
            Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
            var temp = PathName + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(records, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, PathName, true);
        }
    }

    static Dictionary<string, NoteRecord> LoadRecords()
    {
        try { return File.Exists(PathName) ? JsonSerializer.Deserialize<Dictionary<string, NoteRecord>>(File.ReadAllText(PathName)) ?? new(StringComparer.Ordinal) : new(StringComparer.Ordinal); }
        catch { return new(StringComparer.Ordinal); }
    }
}
