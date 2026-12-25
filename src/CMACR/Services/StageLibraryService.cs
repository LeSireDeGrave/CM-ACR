using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CMACR.Models;

namespace CMACR.Services;
public static class StageLibraryService
{
    static readonly JsonSerializerOptions json = new() { WriteIndented = true };
    static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "settings.json");
    static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "Library");
    public static string Root
    {
        get { try { if (File.Exists(SettingsPath)) return JsonDocument.Parse(File.ReadAllText(SettingsPath)).RootElement.GetProperty("LibraryRoot").GetString() ?? DefaultRoot; } catch { } return DefaultRoot; }
    }
    static string CatalogPath => Path.Combine(Root, "Rallies", "catalog.json");
    public static List<StagePackage> Load()
    {
        try { return File.Exists(CatalogPath) ? JsonSerializer.Deserialize<List<StagePackage>>(File.ReadAllText(CatalogPath)) ?? [] : []; }
        catch { return []; }
    }
    public static List<StagePackage> RemoveUnsupportedFromCatalog()
    {
        var packages = Load();
        var unsupported = packages.Where(package => !package.IsInstallable).ToArray();
        if (unsupported.Length == 0) return packages;
        foreach (var package in unsupported) RemoveOwnedArchiveCopy(package);
        var retained = packages.Where(package => package.IsInstallable).ToList();
        Save(retained);
        return retained;
    }
    static void RemoveOwnedArchiveCopy(StagePackage package)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(package.OriginalPath) || string.IsNullOrWhiteSpace(package.ArchivePath)) return;
            var archive = Path.GetFullPath(package.ArchivePath);
            var original = Path.GetFullPath(package.OriginalPath);
            if (archive.Equals(original, StringComparison.OrdinalIgnoreCase)) return;
            var safeId = string.Concat(package.Id.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            var ownedFolder = Path.GetFullPath(Path.Combine(Root, "Rallies", safeId));
            var parent = Path.GetDirectoryName(archive);
            if (parent is null || !parent.Equals(ownedFolder, StringComparison.OrdinalIgnoreCase)) return;
            if (!File.Exists(archive) || (File.GetAttributes(archive) & FileAttributes.ReparsePoint) != 0) return;
            File.Delete(archive);
            if (Directory.Exists(ownedFolder) && !Directory.EnumerateFileSystemEntries(ownedFolder).Any()) Directory.Delete(ownedFolder);
        }
        catch { }
    }
    public static void Save(IEnumerable<StagePackage> packages)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath)!);
        var temp = CatalogPath + ".tmp"; File.WriteAllText(temp, JsonSerializer.Serialize(packages, json)); File.Move(temp, CatalogPath, true);
    }
    public static async Task ChangeRootAsync(string newRoot, IEnumerable<StagePackage> packages, IEnumerable<SetupEntry>? setups = null, IEnumerable<LiveryPackage>? liveries = null, CancellationToken token = default)
    {
        newRoot = Path.GetFullPath(newRoot); Directory.CreateDirectory(newRoot);
        foreach (var package in packages)
        {
            token.ThrowIfCancellationRequested();
            if (!File.Exists(package.ArchivePath)) continue;
            var safeId = string.Concat(package.Id.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            var folder = Path.Combine(newRoot, "Rallies", safeId); Directory.CreateDirectory(folder);
            var target = Path.Combine(folder, Path.GetFileName(package.ArchivePath));
            if (File.Exists(target))
            {
                if (new FileInfo(target).Length != new FileInfo(package.ArchivePath).Length || !string.Equals(await HashAsync(target, token), await HashAsync(package.ArchivePath, token), StringComparison.OrdinalIgnoreCase))
                    target = Path.Combine(folder, Path.GetFileNameWithoutExtension(target) + "-" + Guid.NewGuid().ToString("N")[..8] + Path.GetExtension(target));
            }
            if (!File.Exists(target))
            {
                var temp = target + ".incoming";
                try { await using (var input = File.OpenRead(package.ArchivePath)) await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024, true)) { await input.CopyToAsync(output, token); await output.FlushAsync(token); } File.Move(temp, target); }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            package.ArchivePath = target;
        }
        if (setups is not null)
        {
            var moved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var setup in setups)
            {
                token.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(setup.LocalJsonPath) || !File.Exists(setup.LocalJsonPath)) continue;
                if (!moved.TryGetValue(setup.LocalJsonPath, out var target))
                {
                    var folder = Path.Combine(newRoot, "Setups"); Directory.CreateDirectory(folder);
                    target = Path.Combine(folder, Path.GetFileName(setup.LocalJsonPath));
                    if (!File.Exists(target) || new FileInfo(target).Length != new FileInfo(setup.LocalJsonPath).Length || !string.Equals(await HashAsync(target, token), await HashAsync(setup.LocalJsonPath, token), StringComparison.OrdinalIgnoreCase))
                    {
                        target = Path.Combine(folder, Guid.NewGuid().ToString("N") + Path.GetExtension(setup.LocalJsonPath));
                        File.Copy(setup.LocalJsonPath, target, false);
                    }
                    moved[setup.LocalJsonPath] = target;
                }
                setup.LocalJsonPath = target;
            }
        }
        var liveryList = liveries?.ToList() ?? [];
        foreach (var livery in liveryList)
        {
            token.ThrowIfCancellationRequested();
            if (!livery.IsManaged || !Directory.Exists(livery.LibraryPath)) continue;
            var folder = Path.Combine(newRoot, "Liveries", livery.CarId); Directory.CreateDirectory(folder);
            var target = Path.Combine(folder, livery.Name);
            if (Directory.Exists(target))
            {
                try { if (await HashDirectoryAsync(target, token) == livery.Sha256) { livery.LibraryPath = target; continue; } } catch { }
                target = Path.Combine(folder, livery.Name + "-" + Guid.NewGuid().ToString("N")[..8]);
            }
            await CopyDirectoryAsync(livery.LibraryPath, target, token);
            livery.LibraryPath = target;
            livery.ThumbnailPath = File.Exists(Path.Combine(target, "icon.png")) ? Path.Combine(target, "icon.png") : null;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var settings = File.Exists(SettingsPath) ? JsonNode.Parse(File.ReadAllText(SettingsPath)) as JsonObject ?? new JsonObject() : new JsonObject();
        settings["LibraryRoot"] = newRoot;
        var settingsTemp = SettingsPath + ".tmp"; File.WriteAllText(settingsTemp, settings.ToJsonString(json)); File.Move(settingsTemp, SettingsPath, true);
        Save(packages);
        if (liveries is not null) LiveryLibraryService.Save(liveryList);
    }
    static async Task<string> HashAsync(string path, CancellationToken token)
    {
        await using var stream = File.OpenRead(path); return Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
    }
    static async Task<string> HashDirectoryAsync(string path, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
        {
            token.ThrowIfCancellationRequested(); hash.AppendData(System.Text.Encoding.UTF8.GetBytes(Path.GetRelativePath(path, file).Replace('\\', '/')));
            await using var stream = File.OpenRead(file); hash.AppendData(await SHA256.HashDataAsync(stream, token));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    static async Task CopyDirectoryAsync(string source, string destination, CancellationToken token)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            token.ThrowIfCancellationRequested(); var target = Path.Combine(destination, Path.GetRelativePath(source, file)); Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await using var input = File.OpenRead(file); await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 128 * 1024, true); await input.CopyToAsync(output, token);
        }
    }
    public static async Task StoreAsync(StagePackage package, StagePackage? existing = null, CancellationToken token = default)
    {
        var safeId = string.Concat(package.Id.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        if (string.IsNullOrWhiteSpace(safeId) || safeId is "." or "..") throw new InvalidDataException("Identifiant de spéciale invalide.");
        var folder = Path.Combine(Root, "Rallies", safeId); Directory.CreateDirectory(folder);
        var leaf = Path.GetFileName(package.OriginalPath);
        if (string.IsNullOrWhiteSpace(leaf)) leaf = safeId + ".rar";
        var target = Path.Combine(folder, leaf);
        var targetMatches = false;
        if (File.Exists(target) && new FileInfo(target).Length == new FileInfo(package.OriginalPath).Length)
            targetMatches = string.Equals(await HashAsync(target, token), await HashAsync(package.OriginalPath, token), StringComparison.OrdinalIgnoreCase);
        if (!targetMatches)
        {
            if (File.Exists(target)) target = Path.Combine(folder, Path.GetFileNameWithoutExtension(leaf) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + Path.GetExtension(leaf));
            var temp = target + ".incoming";
            try
            {
                await using (var input = new FileStream(package.OriginalPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true))
                await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024, true))
                { await input.CopyToAsync(output, 1024 * 1024, token); await output.FlushAsync(token); }
                File.Move(temp, target);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        package.ArchivePath = target;
        if (existing is not null)
        {
            package.DateAdded = existing.DateAdded; package.DateInstalled = existing.DateInstalled; package.LastInstalled = existing.LastInstalled;
            package.IsFavorite = existing.IsFavorite; package.ThumbnailPath = existing.ThumbnailPath;
            package.State = existing.State;
            package.InstallDirectory = existing.InstallDirectory; package.DisabledDirectory = existing.DisabledDirectory;
        }
    }
    public static async Task RefreshStateAsync(StagePackage package, string? modsRoot, CancellationToken token = default)
    {
        if (!package.IsInstallable) { package.State = "À qualifier"; return; }
        if (string.IsNullOrWhiteSpace(modsRoot) || !Directory.Exists(modsRoot)) { package.State = "État non vérifié · dossier du jeu introuvable"; return; }
        var enumeration = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true, ReturnSpecialDirectories = false };
        var all = Directory.EnumerateFiles(modsRoot, "*", enumeration).Where(p => !p.Contains(".cmacr-staging-", StringComparison.OrdinalIgnoreCase)).ToArray();
        var disabledDir = StageInstallService.GetDisabledDirectory(package, modsRoot);
        var found = new Dictionary<StageFile, List<string>>(); var disabled = new Dictionary<StageFile, List<string>>();
        foreach (var file in package.Files)
        {
            found[file] = all.Where(p => Path.GetFileName(p).Equals(file.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            var off = Path.Combine(disabledDir, file.Name);
            disabled[file] = File.Exists(off) ? [off] : [];
        }
        foreach (var file in package.Files)
        {
            foreach (var path in found[file].Concat(disabled[file]))
            {
                token.ThrowIfCancellationRequested();
                await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
                var digest = Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
                if (!digest.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) { package.State = "Incompatible · fichier modifié hors CM-ACR"; return; }
            }
            if (found[file].Count + disabled[file].Count > 1) { package.State = "Doublon · plusieurs copies détectées"; return; }
        }
        var stageDisabled = package.StageFiles.All(f => disabled[f].Count == 1);
        var activeComplete = package.Files.All(f => found[f].Count == 1);
        var sharedAvailable = package.SharedFiles.All(f => found[f].Count + disabled[f].Count == 1);
        if (package.StageFiles.All(f => found[f].Count == 0 && disabled[f].Count == 0))
        {
            package.State = "Non installé";
            package.DateInstalled = null;
            return;
        }
        if (stageDisabled && sharedAvailable)
        {
            package.DisabledDirectory = disabledDir;
            package.State = "Désactivé";
            return;
        }
        if (activeComplete)
        {
            var stageFolders = package.StageFiles.Select(f => Path.GetDirectoryName(found[f][0])!).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (stageFolders.Length == 1) package.InstallDirectory = stageFolders[0];
            package.DisabledDirectory = null;
            package.State = "Installé";
            if (package.DateInstalled is null) package.DateInstalled = package.Files.SelectMany(f => found[f]).Select(File.GetCreationTime).Min();
            package.LastInstalled ??= package.DateInstalled;
            return;
        }
        package.State = "Fichiers manquants";
        package.DateInstalled = null;
    }
}
