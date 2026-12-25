using Microsoft.Win32;

namespace CMACR.Services;
public sealed record GameInfo(string? InstallPath, string UserDataPath, string SavePath, IReadOnlyList<string> Cars, bool SaveExists)
{
    public string? ModsPath => InstallPath is null ? null : Path.Combine(InstallPath, "acr", "Content", "Paks", "~mods");
    public string Status => InstallPath is null ? "Jeu non détecté · sélection manuelle disponible" : "Assetto Corsa Rally détecté";
}
public static class GameDiscovery
{
    public static GameInfo Scan(string? manual = null)
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var user = Path.Combine(documents, "My Games", "acr");
        var local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "acr", "Saved", "SaveGames");
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(manual)) candidates.Add(manual);
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steam = key?.GetValue("SteamPath") as string;
            if (!string.IsNullOrWhiteSpace(steam))
            {
                candidates.Add(Path.Combine(steam, "steamapps", "common", "Assetto Corsa Rally"));
                var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf)) foreach (var line in File.ReadLines(vdf))
                { var parts = line.Split('"'); if (parts.Length >= 4 && Path.IsPathRooted(parts[3])) candidates.Add(Path.Combine(parts[3], "steamapps", "common", "Assetto Corsa Rally")); }
            }
        } catch { }
        var found = candidates.FirstOrDefault(p => Directory.Exists(Path.Combine(p, "acr")) || Directory.Exists(p) && Path.GetFileName(p).Contains("Rally", StringComparison.OrdinalIgnoreCase));
        var liveryRoot = Path.Combine(user, "Liveries");
        var cars = Directory.Exists(liveryRoot) ? Directory.GetDirectories(liveryRoot).Select(Path.GetFileName).Where(x => !string.IsNullOrWhiteSpace(x)).Cast<string>().Order().ToArray() : Array.Empty<string>();
        return new(found, user, Path.Combine(local, "CarSetupsDataSaveSlot.sav"), cars, File.Exists(Path.Combine(local, "CarSetupsDataSaveSlot.sav")));
    }
}
