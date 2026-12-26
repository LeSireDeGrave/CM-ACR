using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using CMACR.Models;
using SharpCompress.Archives;

namespace CMACR.Services;

/// <summary>Recognizes known ACR stage payloads from their Unreal triplets. It never runs archive scripts.</summary>
public static class StageArchiveAnalyzer
{
    const long MaxEntryBytes = 8L * 1024 * 1024 * 1024;
    const long MaxTotalBytes = 24L * 1024 * 1024 * 1024;
    static readonly HashSet<string> UnrealExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pak", ".ucas", ".utoc" };

    sealed record Payload(string ArchivePath, string TargetName, string Extension, long Size, string Hash);

    static string SafeKey(string key)
    {
        var normalized = key.Replace('\\', '/');
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(p => p is "." or ".." || p.Contains(':') || p.StartsWith('.')))
            throw new InvalidDataException("Chemin d’entrée non sûr dans l’archive.");
        return normalized;
    }

    static string TargetName(string key)
    {
        var leaf = key[(key.LastIndexOf('/') + 1)..];
        const string marker = "~mods/";
        var markerAt = leaf.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerAt >= 0) leaf = leaf[(markerAt + marker.Length)..];
        return Path.GetFileName(leaf);
    }

    static string IdFromStage(string name)
    {
        var stem = Path.GetFileNameWithoutExtension(name);
        if (stem.StartsWith("zz_acrmg_s_", StringComparison.OrdinalIgnoreCase)) return stem;
        if (stem.StartsWith("acrb_s_", StringComparison.OrdinalIgnoreCase)) return stem;
        throw new InvalidDataException("Identifiant de spéciale non reconnu dans le nom du paquet Unreal.");
    }

    public static StagePackage Analyze(string path)
    {
        return Analyze(path, null);
    }

    static StagePackage Analyze(string path, string? rootName)
    {
        using var archive = ArchiveFactory.OpenArchive(path);
        var payloads = new List<Payload>();
        var creditPayloads = new List<Payload>();
        long total = 0;
        foreach (var entry in archive.Entries.Where(x => !x.IsDirectory))
        {
            var safe = SafeKey(entry.Key);
            var ext = Path.GetExtension(safe);
            if (safe.EndsWith(".CREDITS.md", StringComparison.OrdinalIgnoreCase))
            {
                if (entry.Size < 0 || entry.Size > 1024 * 1024 || (total += entry.Size) > MaxTotalBytes)
                    throw new InvalidDataException("Taille des crédits hors limites.");
                using var creditStream = entry.OpenEntryStream();
                creditPayloads.Add(new(safe, TargetName(safe), ext, entry.Size, Convert.ToHexString(SHA256.HashData(creditStream))));
                continue;
            }
            if (!UnrealExtensions.Contains(ext)) continue;
            if (entry.Size < 0 || entry.Size > MaxEntryBytes || (total += entry.Size) > MaxTotalBytes)
                throw new InvalidDataException("Taille d’archive hors limites.");
            var target = TargetName(safe);
            if (!UnrealExtensions.Contains(Path.GetExtension(target))) continue;
            using var stream = entry.OpenEntryStream();
            payloads.Add(new(safe, target, Path.GetExtension(target), entry.Size, Convert.ToHexString(SHA256.HashData(stream))));
        }
        return BuildPackage(path, payloads, key =>
        {
            using var current = ArchiveFactory.OpenArchive(path);
            var item = current.Entries.FirstOrDefault(e => !e.IsDirectory && e.Key.Replace('\\', '/').Equals(key.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase));
            if (item is null) return null;
            using var stream = item.OpenEntryStream(); using var reader = new StreamReader(stream, Encoding.UTF8, true);
            return reader.ReadToEnd();
        }, rootName, creditPayloads);
    }

    /// <summary>Snapshots recognized Unreal payloads to a CM-ACR-owned ZIP, excluding all scripts and installers.</summary>
    public static StagePackage AnalyzeFolder(string folder, string snapshotPath)
    {
        var root = Path.GetFullPath(folder);
        var enumeration = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true, ReturnSpecialDirectories = false };
        var paths = Directory.EnumerateFiles(root, "*", enumeration).Where(p => UnrealExtensions.Contains(Path.GetExtension(p)) || Path.GetFileName(p).EndsWith(".CREDITS.md", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (paths.Length == 0) throw new InvalidDataException("Aucun fichier de spéciale Unreal (.pak/.ucas/.utoc) reconnu dans ce dossier.");
        Directory.CreateDirectory(Path.GetDirectoryName(snapshotPath)!);
        long total = 0;
        using (var output = ZipFile.Open(snapshotPath, ZipArchiveMode.Create))
        {
            foreach (var file in paths)
            {
                var info = new FileInfo(file);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Les liens de fichiers ne sont pas importés.");
                if ((total += info.Length) > MaxTotalBytes) throw new InvalidDataException("Taille totale du dossier hors limites.");
                var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                SafeKey(relative);
                if (info.Length > MaxEntryBytes) throw new InvalidDataException("Taille de fichier hors limites.");
                output.CreateEntryFromFile(file, relative, CompressionLevel.NoCompression);
            }
        }
        try { var package = Analyze(snapshotPath, Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))); package.OriginalPath = snapshotPath; return package; }
        catch { try { File.Delete(snapshotPath); } catch { } throw; }
    }

    static StagePackage BuildPackage(string sourcePath, IReadOnlyList<Payload> payloads, Func<string, string?> readText, string? rootName, IReadOnlyList<Payload> creditPayloads)
    {
        if (payloads.Count == 0) return Unqualified(sourcePath, payloads, rootName, "not-stage");
        var groups = payloads.GroupBy(x => x.ArchivePath[..x.ArchivePath.LastIndexOf('.')], StringComparer.OrdinalIgnoreCase).ToArray();
        foreach (var group in groups)
            if (group.Count() != 3 || !UnrealExtensions.SetEquals(group.Select(x => x.Extension)))
                return Unqualified(sourcePath, payloads, rootName, "incomplete");

        var stageGroups = groups.Where(g =>
        {
            var name = g.First().TargetName;
            var stem = Path.GetFileNameWithoutExtension(name);
            return stem.StartsWith("zz_acrmg_s_", StringComparison.OrdinalIgnoreCase) || stem.StartsWith("acrb_s_", StringComparison.OrdinalIgnoreCase);
        }).ToArray();
        if (stageGroups.Length == 0)
            return Unqualified(sourcePath, payloads, rootName, "role");

        var extras = groups.Except(stageGroups).ToArray();
        foreach (var group in extras)
        {
            var stem = Path.GetFileNameWithoutExtension(group.First().TargetName);
            var allowed = stem.StartsWith("zz_acrmg_registry_", StringComparison.OrdinalIgnoreCase) || stem.StartsWith("pakchunk99-", StringComparison.OrdinalIgnoreCase);
            if (!allowed) return Unqualified(sourcePath, payloads, rootName, "dependencies");
        }

        var selectedGroups = stageGroups.Concat(extras).ToArray();
        var selectedUnreal = selectedGroups.SelectMany(x => x).ToArray();
        var stageStems = stageGroups.Select(g => Path.GetFileNameWithoutExtension(g.First().TargetName)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var creditsForStages = creditPayloads.Where(c => stageStems.Contains(c.TargetName[..^".CREDITS.md".Length])).ToArray();
        var selected = selectedUnreal.Concat(creditsForStages).ToArray();
        if (selected.Select(x => x.TargetName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != selected.Length)
            return Unqualified(sourcePath, payloads, rootName, "conflict");

        var stageIds = stageGroups.Select(g => IdFromStage(g.First().TargetName)).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        var stagePayloads = stageGroups.SelectMany(g => g).ToHashSet();
        var stageId = stageIds.Length == 1 ? stageIds[0] : "bundle_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", stageIds))))[..16].ToLowerInvariant();
        var root = rootName ?? Path.GetFileNameWithoutExtension(sourcePath);
        var credits = string.Join("\n\n", creditsForStages.Select(c => readText(c.ArchivePath)).Where(c => c is not null));
        var stageLabels = stageIds.Select(id => id.Replace("zz_acrmg_s_", "", StringComparison.OrdinalIgnoreCase).Replace("acrb_s_", "", StringComparison.OrdinalIgnoreCase).Replace('_', ' ')).ToArray();
        var display = stageIds.Length == 1 ? root + " · " + stageLabels[0] : root + " · " + string.Join(" + ", stageLabels);
        if (!string.IsNullOrWhiteSpace(credits))
        {
            var heading = credits.Split('\n').Select(x => x.Trim().TrimStart('#', ' ')).FirstOrDefault(x => x.Contains("SS", StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(heading)) display = heading;
        }
        string? version = null;
        if (credits is not null)
        {
            var marker = "ACR Map Generator "; var index = credits.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index >= 0) version = credits[(index + marker.Length)..].Split([' ', '\r', '\n', '-', '—'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        }
        var files = selected.Select(x => new StageFile(x.TargetName, x.Size, x.ArchivePath, !stagePayloads.Contains(x) && !creditsForStages.Contains(x), x.Hash)).ToArray();
        return new() { Id = stageId, Name = display, ArchivePath = Path.GetFullPath(sourcePath), OriginalPath = Path.GetFullPath(sourcePath), ArchiveRoot = root, Files = files, Credits = credits, Version = version, LastUpdated = File.GetLastWriteTime(sourcePath) };
    }

    static StagePackage Unqualified(string sourcePath, IReadOnlyList<Payload> payloads, string? rootName, string reasonCode)
    {
        var root = rootName ?? Path.GetFileNameWithoutExtension(sourcePath);
        string identity;
        if (payloads.Count == 0) { using var stream = File.OpenRead(sourcePath); identity = Convert.ToHexString(SHA256.HashData(stream)); }
        else identity = string.Join("|", payloads.Select(x => $"{x.TargetName}:{x.Size}:{x.Hash}").Order(StringComparer.OrdinalIgnoreCase));
        var id = "unqualified_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..16].ToLowerInvariant();
        return new StagePackage { Id = id, Name = root, ArchivePath = Path.GetFullPath(sourcePath), OriginalPath = Path.GetFullPath(sourcePath), ArchiveRoot = root, Files = [], UnqualifiedFiles = payloads.Select(x => x.TargetName).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), Compatibility = "À qualifier", QualificationCode = reasonCode, State = "À qualifier", LastUpdated = File.GetLastWriteTime(sourcePath) };
    }

    static string? FindCredits(string path)
    {
        using var archive = ArchiveFactory.OpenArchive(path);
        return archive.Entries.FirstOrDefault(e => !e.IsDirectory && e.Key.EndsWith(".CREDITS.md", StringComparison.OrdinalIgnoreCase))?.Key;
    }
}
