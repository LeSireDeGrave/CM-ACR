using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CMACR.Models;

namespace CMACR.Services;

/// <summary>Conservative, read-only inventory reader for the observed ACR GVAS setup save.</summary>
public static class AcrSetupSaveReader
{
    static readonly Regex VersionPattern = new(@"^\d+\.\d+\.\d+\.\d+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    static readonly HashSet<string> Surfaces = new(StringComparer.OrdinalIgnoreCase) { "Gravel", "Tarmac", "Snow" };

    public static IReadOnlyList<SetupEntry> ReadPersonalSetups(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 16 || Encoding.ASCII.GetString(bytes, 0, 4) != "GVAS" || !Contains(bytes, "CarSetupsSaveGameData"))
            return [];

        var strings = ReadAsciiFStrings(bytes);
        var result = new List<SetupEntry>();
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < strings.Count; i++)
        {
            var version = strings[i].Value;
            if (!VersionPattern.IsMatch(version) || i + 2 >= strings.Count) continue;
            var car = strings[i + 1].Value;
            if (!LooksLikeCarId(car)) continue;

            var modern = version.StartsWith("0.5.", StringComparison.Ordinal) || version.StartsWith("0.6.", StringComparison.Ordinal) || version.StartsWith("0.7.", StringComparison.Ordinal);
            var name = i > 0 ? strings[i - 1].Value : "";
            var author = "";
            if (modern && i > 1)
            {
                author = name;
                name = strings[i - 2].Value;
            }
            var stage = strings[i + 2].Value;
            var surface = i + 3 < strings.Count && Surfaces.Contains(strings[i + 3].Value) ? strings[i + 3].Value : "";

            // Metadata only: the save's full binary parameter records are not yet qualified for editing/export.
            var raw = JsonSerializer.Serialize(new
            {
                CarName = car,
                UserDefinedName = name,
                ExportedBy = author,
                StageName = stage,
                Surface = surface,
                GameVersion = version,
                Properties = new Dictionary<string, string>()
            });
            var identity = string.Join("\u001f", car, name, stage, surface, version);
            occurrences.TryGetValue(identity, out var occurrence);
            occurrences[identity] = occurrence + 1;
            result.Add(new SetupEntry(car, MainWindow.DisplayCarName(car), name, author, surface, stage, version, "", Path.GetFileName(path), raw)
            {
                Origin = SetupOrigin.AcrPersonal,
                DateAdded = DateTime.MinValue,
                NotebookId = SetupNotebookService.CreateId(car, name, stage, surface, version, "acr-personal-occurrence-" + occurrence)
            });
        }
        foreach (var item in result) SetupNotebookService.Apply(item);
        return result;
    }

    static List<(int Offset, string Value)> ReadAsciiFStrings(byte[] bytes)
    {
        var result = new List<(int, string)>();
        for (var offset = 0; offset <= bytes.Length - 5;)
        {
            var length = BitConverter.ToInt32(bytes, offset);
            if (length is > 1 and <= 240 && offset + 4 + length <= bytes.Length && bytes[offset + 4 + length - 1] == 0)
            {
                var printable = true;
                for (var j = offset + 4; j < offset + 4 + length - 1; j++)
                    if (bytes[j] is < 32 or > 126) { printable = false; break; }
                if (printable)
                {
                    var value = Encoding.ASCII.GetString(bytes, offset + 4, length - 1);
                    if (value.Length > 0)
                    {
                        result.Add((offset, value));
                        offset += 4 + length;
                        continue;
                    }
                }
            }
            offset++;
        }
        return result;
    }

    static bool LooksLikeCarId(string value) => value.Length >= 4 && value.All(c => char.IsAsciiLetterOrDigit(c)) &&
        (value.Contains("Rally", StringComparison.OrdinalIgnoreCase) || value.Contains("Impreza", StringComparison.OrdinalIgnoreCase) || value.Contains("Stratos", StringComparison.OrdinalIgnoreCase) || value.Contains("Quattro", StringComparison.OrdinalIgnoreCase) || value.Contains("GTA", StringComparison.OrdinalIgnoreCase) || value.Contains("Delta", StringComparison.OrdinalIgnoreCase) || value.Contains("Cooper", StringComparison.OrdinalIgnoreCase) || value.Contains("MaxiKitCar", StringComparison.OrdinalIgnoreCase) || value.Contains("Peugeot206", StringComparison.OrdinalIgnoreCase) || value.Contains("XsaraWRC", StringComparison.OrdinalIgnoreCase) || value.Contains("PoloGTI", StringComparison.OrdinalIgnoreCase));

    static bool Contains(byte[] bytes, string marker)
    {
        var needle = Encoding.ASCII.GetBytes(marker);
        return bytes.AsSpan().IndexOf(needle) >= 0;
    }
}
