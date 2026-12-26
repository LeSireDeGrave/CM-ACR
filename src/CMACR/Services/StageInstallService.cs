using System.Security.Cryptography;
using SharpCompress.Archives;
using CMACR.Models;

namespace CMACR.Services;

public sealed record StageInstallResult(bool Success, string Message);

public static class StageInstallService
{
    static readonly EnumerationOptions Enumeration = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System,
        IgnoreInaccessible = true,
        ReturnSpecialDirectories = false
    };

    public static bool ProcessIsRunning() =>
        System.Diagnostics.Process.GetProcessesByName("acr").Length > 0 ||
        System.Diagnostics.Process.GetProcessesByName("acr-Win64-Shipping").Length > 0;

    static string SafeId(string value)
    {
        var id = string.Concat(value.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        if (string.IsNullOrWhiteSpace(id) || id is "." or "..") throw new InvalidDataException("Identifiant de spéciale invalide.");
        return id;
    }

    static string Full(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    static bool IsInside(string path, string root) => Full(path).StartsWith(Full(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    static void RejectLinkedDestination(string root, string destination)
    {
        if (!IsInside(destination, root)) throw new InvalidDataException("Destination hors du dossier ~mods.");
        var current = Full(root);
        if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Le dossier ~mods est un lien.");
        foreach (var segment in Path.GetRelativePath(current, destination).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Un dossier de destination est un lien.");
        }
    }
    static string DisabledRoot(string modsRoot) => Path.GetFullPath(Path.Combine(modsRoot, "..", "..", "..", "..", "ACR-Disabled-Mods"));
    static string DisabledDir(StagePackage package, string modsRoot) => Path.Combine(DisabledRoot(modsRoot), SafeId(package.Id));
    public static string GetDisabledDirectory(StagePackage package, string modsRoot) => DisabledDir(package, modsRoot);

    static IEnumerable<string> EnumerateFiles(string root)
    {
        if (!Directory.Exists(root)) return [];
        return Directory.EnumerateFiles(root, "*", Enumeration).Where(p => !p.Contains(".cmacr-staging-", StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    static async Task<string> HashAsync(string path, CancellationToken token = default)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
    }

    static async Task<List<string>> FindExpectedAsync(string root, StageFile expected, CancellationToken token)
    {
        var found = new List<string>();
        foreach (var path in EnumerateFiles(root).Where(p => Path.GetFileName(p).Equals(expected.Name, StringComparison.OrdinalIgnoreCase)))
        {
            token.ThrowIfCancellationRequested();
            if ((await HashAsync(path, token)).Equals(expected.Sha256, StringComparison.OrdinalIgnoreCase)) found.Add(path);
            else throw new InvalidDataException($"Le fichier {expected.Name} a été modifié hors de CM-ACR : {path}");
        }
        return found;
    }

    internal static async Task ValidateArchiveAsync(StagePackage package, CancellationToken token)
    {
        if (!File.Exists(package.ArchivePath)) throw new FileNotFoundException("L’archive conservée dans la bibliothèque est introuvable.", package.ArchivePath);
        // A legacy catalogue may list only part of an archive. Never use it as
        // proof of a complete installation or as authority for moving files.
        var current = StageArchiveAnalyzer.Analyze(package.ArchivePath);
        if (!current.IsInstallable || current.Files.Count != package.Files.Count ||
            current.Files.Any(actual => !package.Files.Any(saved =>
                saved.Name.Equals(actual.Name, StringComparison.OrdinalIgnoreCase) &&
                saved.ArchivePath.Replace('\\', '/').Equals(actual.ArchivePath.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase) &&
                saved.Size == actual.Size && saved.Shared == actual.Shared &&
                saved.Sha256.Equals(actual.Sha256, StringComparison.OrdinalIgnoreCase))))
            throw new InvalidDataException("Le manifeste du catalogue ne correspond pas à l'analyse complète de l'archive. Réimportez l'archive avant toute opération.");
        using var archive = ArchiveFactory.OpenArchive(package.ArchivePath);
        var entries = archive.Entries.Where(x => !x.IsDirectory).ToDictionary(x => x.Key.Replace('\\', '/'), StringComparer.OrdinalIgnoreCase);
        foreach (var file in package.Files)
        {
            token.ThrowIfCancellationRequested();
            if (!entries.TryGetValue(file.ArchivePath.Replace('\\', '/'), out var entry)) throw new InvalidDataException("L’archive conservée ne contient plus le paquet analysé.");
            using var input = entry.OpenEntryStream();
            var digest = Convert.ToHexString(SHA256.HashData(input));
            if (entry.Size != file.Size || !digest.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"L’empreinte de {file.Name} ne correspond plus au catalogue.");
        }
    }

    public static async Task<StageInstallResult> InstallAsync(StagePackage package, string modsRoot, CancellationToken token = default)
    {
        try
        {
            if (!package.IsInstallable) return new(false, package.CatalogWarning ?? "Archive à qualifier; aucune installation autorisée.");
            if (ProcessIsRunning()) return new(false, "Ferme Assetto Corsa Rally avant d’installer une spéciale.");
            if (!Directory.Exists(modsRoot)) return new(false, "Le dossier ~mods détecté n’existe plus.");
            if (Directory.Exists(package.DisabledDirectory) || Directory.Exists(DisabledDir(package, modsRoot))) return new(false, "Cette spéciale est désactivée. Utilise Activer pour la remettre dans ACR.");
            await ValidateArchiveAsync(package, token);
            var all = EnumerateFiles(modsRoot).ToArray();
            var already = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var expected in package.Files)
            {
                var matchingNames = all.Where(p => Path.GetFileName(p).Equals(expected.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
                var matches = new List<string>();
                foreach (var candidate in matchingNames)
                {
                    token.ThrowIfCancellationRequested();
                    if (!(await HashAsync(candidate, token)).Equals(expected.Sha256, StringComparison.OrdinalIgnoreCase))
                        return new(false, $"Conflit : {expected.Name} existe avec un contenu différent. Aucun fichier n’a été remplacé.");
                    matches.Add(candidate);
                }
                if (matches.Count > 1) return new(false, $"Doublon : {expected.Name} existe à plusieurs emplacements. Aucun fichier n’a été modifié.");
                if (matches.Count == 1) already[expected.Name] = matches[0];
            }
            if (already.Count == package.Files.Count)
            {
                var stageDirs = package.StageFiles.Select(f => Path.GetDirectoryName(already[f.Name])!).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                if (stageDirs.Length == 1) package.InstallDirectory = stageDirs[0];
                return new(true, "Cette spéciale est déjà installée et tous ses fichiers sont identiques à l’archive.");
            }

            var destination = package.InstallDirectory;
            if (string.IsNullOrWhiteSpace(destination) || !IsInside(destination, modsRoot)) destination = Path.Combine(modsRoot, SafeId(package.Id));
            destination = Full(destination);
            RejectLinkedDestination(modsRoot, destination);
            Directory.CreateDirectory(destination);
            RejectLinkedDestination(modsRoot, destination);
            var missing = package.Files.Where(f => !already.ContainsKey(f.Name)).ToArray();
            var needed = missing.Sum(f => f.Size);
            var drive = new DriveInfo(Path.GetPathRoot(destination)!);
            if (drive.AvailableFreeSpace < needed + 64L * 1024 * 1024) return new(false, "Espace disque insuffisant pour préparer l’installation.");

            var staging = Path.Combine(destination, $".cmacr-staging-{Guid.NewGuid():N}");
            Directory.CreateDirectory(staging);
            var moved = new List<StageFile>();
            try
            {
                using var archive = ArchiveFactory.OpenArchive(package.ArchivePath);
                var entries = archive.Entries.Where(x => !x.IsDirectory).ToDictionary(x => x.Key.Replace('\\', '/'), StringComparer.OrdinalIgnoreCase);
                foreach (var file in missing)
                {
                    token.ThrowIfCancellationRequested();
                    if (!entries.TryGetValue(file.ArchivePath.Replace('\\', '/'), out var entry)) throw new InvalidDataException("Entrée absente de l’archive source.");
                    var stagedPath = Path.Combine(staging, file.Name);
                    await using (var input = entry.OpenEntryStream())
                    await using (var output = new FileStream(stagedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024, true))
                    { await input.CopyToAsync(output, 1024 * 1024, token); await output.FlushAsync(token); }
                    if (new FileInfo(stagedPath).Length != file.Size || !(await HashAsync(stagedPath, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"Vérification après extraction échouée : {file.Name}");
                }
                if (ProcessIsRunning()) throw new InvalidOperationException("ACR a démarré pendant la préparation. Installation annulée.");
                foreach (var file in missing)
                {
                    token.ThrowIfCancellationRequested();
                    var target = Path.Combine(destination, file.Name);
                    if (File.Exists(target)) throw new IOException($"Conflit apparu pendant l’installation : {file.Name}");
                    File.Move(Path.Combine(staging, file.Name), target);
                    moved.Add(file);
                }
                foreach (var file in package.Files)
                {
                    var target = already.TryGetValue(file.Name, out var existing) ? existing : Path.Combine(destination, file.Name);
                    if (!File.Exists(target) || new FileInfo(target).Length != file.Size ||
                        !(await HashAsync(target, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"Vérification finale échouée : {file.Name}");
                }
            }
            catch
            {
                foreach (var file in moved)
                {
                    var target = Path.Combine(destination, file.Name);
                    try { if (File.Exists(target) && (await HashAsync(target, CancellationToken.None)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) File.Delete(target); } catch { }
                }
                throw;
            }
            finally { try { Directory.Delete(staging, true); } catch { } }
            package.InstallDirectory = destination;
            package.DisabledDirectory = null;
            return new(true, "Spéciale installée et vérifiée dans ~mods.");
        }
        catch (Exception ex) { return new(false, "Installation interrompue sans écraser de conflit : " + ex.Message); }
    }

    public static async Task<StageInstallResult> ReinstallAsync(StagePackage package, string modsRoot, CancellationToken token = default)
    {
        if (!package.IsInstallable) return new(false, package.CatalogWarning ?? "Archive à qualifier; aucune réinstallation autorisée.");
        if (ProcessIsRunning()) return new(false, "Ferme Assetto Corsa Rally avant de réinstaller une spéciale.");
        if (Directory.Exists(package.DisabledDirectory)) return new(false, "Cette spéciale est désactivée. Active-la avant de demander une réinstallation.");
        return await InstallAsync(package, modsRoot, token);
    }

    public static async Task<StageInstallResult> DisableAsync(StagePackage package, string modsRoot, CancellationToken token = default)
    {
        try
        {
            if (!package.IsInstallable) return new(false, package.CatalogWarning ?? "Archive à qualifier; aucune désactivation autorisée.");
            if (ProcessIsRunning()) return new(false, "Ferme Assetto Corsa Rally avant de désactiver une spéciale.");
            await ValidateArchiveAsync(package, token);
            var stagePaths = new Dictionary<StageFile, string>();
            foreach (var file in package.StageFiles)
            {
                var matches = await FindExpectedAsync(modsRoot, file, token);
                if (matches.Count != 1) return new(false, $"Impossible de désactiver : {file.Name} est absent ou en doublon.");
                stagePaths[file] = matches[0];
            }
            var stageParents = stagePaths.Values.Select(Path.GetDirectoryName).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (stageParents.Length != 1) return new(false, "Les fichiers de la spéciale sont dispersés. Aucun fichier n’a été déplacé.");
            var installDir = stageParents[0]!;
            package.InstallDirectory = installDir;
            var moves = new Dictionary<StageFile, string>(stagePaths);
            foreach (var shared in package.SharedFiles)
            {
                var matches = await FindExpectedAsync(modsRoot, shared, token);
                if (matches.Count > 1) return new(false, $"Le registre partagé {shared.Name} est en doublon. Aucun fichier n’a été déplacé.");
                if (matches.Count == 0) return new(false, $"Le registre partagé {shared.Name} est absent. Aucun fichier n’a été déplacé.");
                // Ownership cannot be established from neighbouring names.
                // Keep shared resources in place for other managed or manual mods.
            }
            var disabled = DisabledDir(package, modsRoot);
            foreach (var (file, _) in moves)
                if (File.Exists(Path.Combine(disabled, file.Name))) return new(false, $"Un fichier existe déjà dans la zone désactivée : {file.Name}");
            Directory.CreateDirectory(disabled);
            var completed = new List<(StageFile File, string Source)>();
            try
            {
                foreach (var (file, source) in moves)
                {
                    token.ThrowIfCancellationRequested();
                    File.Move(source, Path.Combine(disabled, file.Name));
                    completed.Add((file, source));
                }
            }
            catch
            {
                foreach (var (file, source) in completed.AsEnumerable().Reverse())
                    try { if (File.Exists(Path.Combine(disabled, file.Name)) && !File.Exists(source)) File.Move(Path.Combine(disabled, file.Name), source); } catch { }
                throw;
            }
            package.DisabledDirectory = disabled;
            return new(true, "Spéciale désactivée. Ses fichiers sont conservés dans ACR-Disabled-Mods.");
        }
        catch (Exception ex) { return new(false, "Désactivation interrompue : " + ex.Message); }
    }

    public static async Task<StageInstallResult> ActivateAsync(StagePackage package, string modsRoot, CancellationToken token = default)
    {
        try
        {
            if (!package.IsInstallable) return new(false, package.CatalogWarning ?? "Archive à qualifier; aucune activation autorisée.");
            if (ProcessIsRunning()) return new(false, "Ferme Assetto Corsa Rally avant d’activer une spéciale.");
            await ValidateArchiveAsync(package, token);
            var expectedDisabled = DisabledDir(package, modsRoot);
            var disabled = !string.IsNullOrWhiteSpace(package.DisabledDirectory) && Full(package.DisabledDirectory).Equals(Full(expectedDisabled), StringComparison.OrdinalIgnoreCase)
                ? package.DisabledDirectory : expectedDisabled;
            foreach (var stage in package.StageFiles)
            {
                var path = Path.Combine(disabled, stage.Name);
                if (!File.Exists(path) || !(await HashAsync(path, token)).Equals(stage.Sha256, StringComparison.OrdinalIgnoreCase))
                    return new(false, $"Fichier désactivé manquant ou modifié : {stage.Name}. Le catalogue est conservé.");
            }
            var destination = package.InstallDirectory;
            if (string.IsNullOrWhiteSpace(destination) || !IsInside(destination, modsRoot)) destination = Path.Combine(modsRoot, SafeId(package.Id));
            destination = Full(destination); Directory.CreateDirectory(destination);
            var moves = new List<(StageFile File, string Source, string Target)>();
            var duplicateShared = new List<(StageFile File, string Path)>();
            foreach (var file in package.Files)
            {
                var source = Path.Combine(disabled, file.Name);
                if (!File.Exists(source))
                {
                    if (!file.Shared) return new(false, $"Fichier désactivé manquant : {file.Name}. Aucun fichier n’a été déplacé.");
                    var activeShared = EnumerateFiles(modsRoot).Where(p => Path.GetFileName(p).Equals(file.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
                    if (activeShared.Length != 1 || !(await HashAsync(activeShared[0], token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                        return new(false, $"Registre partagé manquant ou incompatible : {file.Name}. Désinstalle puis réinstalle depuis la bibliothèque.");
                    continue;
                }
                if (!(await HashAsync(source, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) return new(false, $"Fichier désactivé modifié : {file.Name}. Aucun fichier n’a été déplacé.");
                var existing = EnumerateFiles(modsRoot).Where(p => Path.GetFileName(p).Equals(file.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
                foreach (var active in existing)
                    if (!(await HashAsync(active, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) return new(false, $"Conflit d’activation : {file.Name} existe avec un autre contenu.");
                if (existing.Length > 0)
                {
                    if (!file.Shared) return new(false, $"Doublon d’activation : {file.Name} est déjà actif.");
                    duplicateShared.Add((file, source));
                }
                else moves.Add((file, source, Path.Combine(destination, file.Name)));
            }
            if (moves.Any(x => File.Exists(x.Target))) return new(false, "Un fichier cible existe déjà. Aucun fichier n’a été remplacé.");
            var completed = new List<(StageFile File, string Source, string Target)>();
            try
            {
                foreach (var move in moves)
                {
                    token.ThrowIfCancellationRequested(); File.Move(move.Source, move.Target); completed.Add(move);
                }
                foreach (var item in duplicateShared) File.Delete(item.Path);
            }
            catch
            {
                foreach (var move in completed.AsEnumerable().Reverse())
                    try { if (File.Exists(move.Target) && !File.Exists(move.Source)) File.Move(move.Target, move.Source); } catch { }
                throw;
            }
            if (!Directory.EnumerateFileSystemEntries(disabled).Any()) Directory.Delete(disabled);
            package.DisabledDirectory = null; package.InstallDirectory = destination;
            return new(true, "Spéciale activée et fichiers vérifiés.");
        }
        catch (Exception ex) { return new(false, "Activation interrompue : " + ex.Message); }
    }

    public static async Task<StageInstallResult> UninstallAsync(StagePackage package, string modsRoot, CancellationToken token = default)
    {
        try
        {
            if (!package.IsInstallable) return new(false, package.CatalogWarning ?? "Archive à qualifier; aucune désinstallation autorisée.");
            if (ProcessIsRunning()) return new(false, "Ferme Assetto Corsa Rally avant de désinstaller une spéciale.");
            await ValidateArchiveAsync(package, token);
            var expectedDisabled = DisabledDir(package, modsRoot);
            var safeInstallDirectory = !string.IsNullOrWhiteSpace(package.InstallDirectory) && IsInside(package.InstallDirectory, modsRoot) ? package.InstallDirectory : null;
            var safeDisabledDirectory = !string.IsNullOrWhiteSpace(package.DisabledDirectory) && Full(package.DisabledDirectory).Equals(Full(expectedDisabled), StringComparison.OrdinalIgnoreCase) ? package.DisabledDirectory : expectedDisabled;
            var ownedRoots = new[] { safeInstallDirectory, safeDisabledDirectory, expectedDisabled }
                .Where(x => !string.IsNullOrWhiteSpace(x) && Directory.Exists(x)).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var remove = new List<(StageFile File, string Path)>();
            var preserveShared = false;
            foreach (var file in package.Files)
            {
                var found = new List<string>();
                foreach (var root in ownedRoots)
                    foreach (var path in EnumerateFiles(root).Where(p => Path.GetFileName(p).Equals(file.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (!(await HashAsync(path, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                            return new(false, $"Désinstallation bloquée : {file.Name} a été modifié. Aucun fichier n’a été supprimé.");
                        found.Add(path);
                    }
                if (file.Shared)
                {
                    // A matching catalogue entry does not establish exclusive ownership.
                    preserveShared = true;
                    foreach (var outside in EnumerateFiles(modsRoot).Where(p => Path.GetFileName(p).Equals(file.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (!(await HashAsync(outside, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) { preserveShared = true; continue; }
                        if (!found.Contains(outside, StringComparer.OrdinalIgnoreCase)) preserveShared = true;
                    }
                    var sharedLocation = found.FirstOrDefault(p => package.InstallDirectory is not null && Path.GetDirectoryName(p)!.Equals(package.InstallDirectory, StringComparison.OrdinalIgnoreCase));
                    if (sharedLocation is not null)
                    {
                        var stageNames = package.StageFiles.Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                        if (EnumerateFiles(Path.GetDirectoryName(sharedLocation)!).Any(p => Path.GetFileName(p).StartsWith("zz_acrmg_s_", StringComparison.OrdinalIgnoreCase) && !stageNames.Contains(Path.GetFileName(p)))) preserveShared = true;
                    }
                    if (preserveShared) continue;
                }
                foreach (var path in found) remove.Add((file, path));
            }
            foreach (var (file, path) in remove)
            {
                token.ThrowIfCancellationRequested();
                if (File.Exists(path) && (await HashAsync(path, token)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)) File.Delete(path);
            }
            foreach (var root in ownedRoots.OrderByDescending(x => x.Length))
                try { if (Directory.Exists(root) && !Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root); } catch { }
            package.InstallDirectory = null; package.DisabledDirectory = null;
            return new(true, preserveShared ? "Spéciale désinstallée d’ACR. Le registre partagé est conservé car un autre contenu peut l’utiliser." : "Spéciale désinstallée d’ACR. L’archive reste dans la bibliothèque CM-ACR.");
        }
        catch (Exception ex) { return new(false, "Désinstallation interrompue : " + ex.Message); }
    }
}
