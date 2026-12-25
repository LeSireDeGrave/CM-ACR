using System.Security.Cryptography;
using System.Text.Json;
using SharpCompress.Archives;
using CMACR.Models;

namespace CMACR.Services;

public static class LiveryLibraryService
{
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    static string CatalogPath => Path.Combine(StageLibraryService.Root, "Liveries", "catalog.json");
    public static string Root => Path.Combine(StageLibraryService.Root, "Liveries");
    public static List<LiveryPackage> Load()
    {
        try { return File.Exists(CatalogPath) ? JsonSerializer.Deserialize<List<LiveryPackage>>(File.ReadAllText(CatalogPath)) ?? [] : []; }
        catch { return []; }
    }
    public static void RefreshCatalog(string gameLiveryRoot)
    {
        var catalog = Load();
        foreach (var package in catalog)
        {
            try
            {
                if (!package.IsManaged || !Directory.Exists(package.LibraryPath)) { package.State = "missing"; continue; }
                if (!HashDirectory(package.LibraryPath).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) { package.State = "modified"; continue; }
                var target = Path.Combine(gameLiveryRoot, package.CarId, package.Name);
                package.InstalledPath = Directory.Exists(target) ? target : null;
                if (package.InstalledPath is null) package.State = "not-installed";
                else if (HashDirectory(target).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) package.State = "installed";
                else package.State = "modified";
            }
            catch { package.State = "modified"; }
        }
        Save(catalog);
    }
    public static void Save(IEnumerable<LiveryPackage> packages)
    {
        Directory.CreateDirectory(Root); var temp = CatalogPath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(packages, JsonOptions)); File.Move(temp, CatalogPath, true);
    }

    public static List<LiveryPackage> RefreshForCar(string carId, string gameLiveryRoot)
    {
        var catalog = Load(); var managed = catalog.Where(x => x.CarId.Equals(carId, StringComparison.OrdinalIgnoreCase)).ToList();
        var carRoot = Path.Combine(gameLiveryRoot, carId); string[] installed = [];
        try { installed = Directory.Exists(carRoot) ? Directory.GetDirectories(carRoot).Where(x => !Path.GetFileName(x).StartsWith('_') && !Path.GetFileName(x).StartsWith(".cmacr-", StringComparison.OrdinalIgnoreCase)).ToArray() : []; } catch { }
        foreach (var package in managed)
        {
            try
            {
                if (!package.IsManaged || !Directory.Exists(package.LibraryPath)) { package.State = "missing"; continue; }
                if (!HashDirectory(package.LibraryPath).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) { package.State = "modified"; continue; }
                var path = installed.FirstOrDefault(x => Path.GetFileName(x).Equals(package.Name, StringComparison.OrdinalIgnoreCase));
                package.InstalledPath = path;
                if (path is null) package.State = "not-installed";
                else if (HashDirectory(path).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) package.State = "installed";
                else package.State = "modified";
            }
            catch { package.State = "modified"; }
        }
        var discovered = installed.Where(path => !managed.Any(x => x.Name.Equals(Path.GetFileName(path), StringComparison.OrdinalIgnoreCase)))
            .Select(path =>
            {
                try
                {
                    ValidateLiveryDirectory(path);
                    var hash = HashDirectory(path);
                    return string.IsNullOrWhiteSpace(hash) ? null : new LiveryPackage
                    {
                        Id = "external:" + carId + ":" + Path.GetFileName(path), CarId = carId, Name = Path.GetFileName(path), LibraryPath = "", InstalledPath = path,
                        Sha256 = hash, IsManaged = false, DateAdded = null, DateInstalled = null, State = "installed"
                    };
                }
                catch { return null; }
            }).Where(x => x is not null).Cast<LiveryPackage>().ToList();
        Save(catalog);
        return managed.Concat(discovered).OrderByDescending(x => x.DateAdded ?? DateTime.MinValue).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static void ToggleFavorite(LiveryPackage package)
    {
        if (!package.IsManaged) return;
        package.IsFavorite = !package.IsFavorite; Save(Load().Select(x => x.Id == package.Id ? package : x));
    }

    public static async Task<LiveryPackage> UninstallAsync(LiveryPackage package, string gameLiveryRoot, CancellationToken token = default)
    {
        if (!package.IsManaged) package = await SaveExistingToLibraryAsync(package, gameLiveryRoot, token);
        Uninstall(package, gameLiveryRoot);
        return package;
    }

    public static async Task<LiveryPackage> SaveExistingToLibraryAsync(LiveryPackage package, string gameLiveryRoot, CancellationToken token = default)
    {
        if (package.IsManaged) return package;
        EnsureGameClosed();
        var source = ResolveInstalledPath(package, gameLiveryRoot);
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException("The selected ACR livery is no longer installed.");
        ValidateLiveryDirectory(source);
        var sourceHash = HashDirectory(source);
        if (string.IsNullOrWhiteSpace(sourceHash) || !sourceHash.Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The selected livery changed after it was detected. Its files were preserved.");

        var catalog = Load();
        var duplicate = catalog.FirstOrDefault(x => x.CarId.Equals(package.CarId, StringComparison.OrdinalIgnoreCase) && x.Name.Equals(package.Name, StringComparison.OrdinalIgnoreCase));
        if (duplicate is not null && duplicate.Id != package.Id)
        {
            if (!duplicate.Sha256.Equals(sourceHash, StringComparison.OrdinalIgnoreCase)) throw new IOException("A different CM-ACR library livery already uses this vehicle and name. It was preserved.");
            package = duplicate;
        }
        var destination = ResolveLibraryPath(package.CarId, package.Name);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if (Directory.Exists(destination))
        {
            if (!HashDirectory(destination).Equals(sourceHash, StringComparison.OrdinalIgnoreCase)) throw new IOException("Different content already uses this CM-ACR library path. It was preserved.");
        }
        else
        {
            var staging = destination + ".incoming-" + Guid.NewGuid().ToString("N");
            try
            {
                await CopyDirectoryAsync(source, staging, token);
                if (!HashDirectory(staging).Equals(sourceHash, StringComparison.OrdinalIgnoreCase) || !HashDirectory(source).Equals(sourceHash, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The selected livery changed while its library copy was being made. The game files were preserved.");
                Directory.Move(staging, destination);
            }
            finally { if (Directory.Exists(staging)) try { Directory.Delete(staging, true); } catch { } }
        }

        package.LibraryPath = destination; package.Sha256 = sourceHash; package.IsManaged = true; package.DateAdded ??= DateTime.Now;
        package.ThumbnailPath = File.Exists(Path.Combine(destination, "icon.png")) ? Path.Combine(destination, "icon.png") : null;
        package.InstalledPath = source; package.State = "installed";
        var index = catalog.FindIndex(x => x.Id == package.Id);
        if (index >= 0) catalog[index] = package; else catalog.Add(package);
        Save(catalog);
        return package;
    }

    public static void Uninstall(LiveryPackage package, string gameLiveryRoot)
    {
        if (!package.IsManaged) throw new InvalidOperationException("This pre-existing ACR livery is not managed by CM-ACR and will be preserved.");
        EnsureGameClosed();
        var expectedLibraryPath = ResolveLibraryPath(package.CarId, package.Name);
        if (!Path.GetFullPath(package.LibraryPath).Equals(expectedLibraryPath, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library path does not match the selected livery.");
        if (!Directory.Exists(package.LibraryPath) || !HashDirectory(package.LibraryPath).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library copy changed or is missing. The installed files were preserved.");
        var target = ResolveInstalledPath(package, gameLiveryRoot);
        if (!Directory.Exists(target)) { package.State = "not-installed"; package.InstalledPath = null; Save(Load().Select(x => x.Id == package.Id ? package : x)); return; }
        ValidateLiveryDirectory(target);
        if (!HashDirectory(target).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The installed livery was changed outside CM-ACR. Its files were preserved.");
        Directory.Delete(target, true); package.State = "not-installed"; package.InstalledPath = null;
        Save(Load().Select(x => x.Id == package.Id ? package : x));
    }

    public static void DeletePermanently(LiveryPackage package, string gameLiveryRoot)
    {
        EnsureGameClosed();
        var installed = ResolveInstalledPath(package, gameLiveryRoot);
        if (Directory.Exists(installed))
        {
            ValidateLiveryDirectory(installed);
            if (string.IsNullOrWhiteSpace(package.Sha256) || !HashDirectory(installed).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The selected livery changed outside CM-ACR. Its files were preserved.");
        }
        if (package.IsManaged && Directory.Exists(package.LibraryPath))
        {
            var expectedLibraryPath = ResolveLibraryPath(package.CarId, package.Name);
            if (!Path.GetFullPath(package.LibraryPath).Equals(expectedLibraryPath, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library path does not match the selected livery.");
            ValidateLiveryDirectory(package.LibraryPath);
            if (!HashDirectory(package.LibraryPath).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library copy changed. It was preserved.");
        }
        if (Directory.Exists(installed)) Directory.Delete(installed, true);
        if (package.IsManaged && Directory.Exists(package.LibraryPath)) Directory.Delete(package.LibraryPath, true);
        Save(Load().Where(x => x.Id != package.Id));
    }

    static string ResolveInstalledPath(LiveryPackage package, string gameLiveryRoot)
    {
        if (string.IsNullOrWhiteSpace(package.CarId) || !Path.GetFileName(package.CarId).Equals(package.CarId, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(package.Name) || !Path.GetFileName(package.Name).Equals(package.Name, StringComparison.Ordinal) || package.Name is "." or "..")
            throw new InvalidDataException("The selected livery has an unsafe vehicle or folder name.");
        var root = Path.GetFullPath(gameLiveryRoot);
        var carRoot = Path.GetFullPath(Path.Combine(root, package.CarId));
        if (!Path.GetDirectoryName(carRoot)!.Equals(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The selected vehicle path is outside the ACR livery folder.");
        var target = Path.GetFullPath(Path.Combine(carRoot, package.Name));
        if (!Path.GetDirectoryName(target)!.Equals(carRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The selected livery path is outside its vehicle folder.");
        if (!string.IsNullOrWhiteSpace(package.InstalledPath) && !Path.GetFullPath(package.InstalledPath).Equals(target, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The selected livery path changed after detection.");
        return target;
    }

    static string ResolveLibraryPath(string carId, string name)
    {
        if (string.IsNullOrWhiteSpace(carId) || !Path.GetFileName(carId).Equals(carId, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(name) || !Path.GetFileName(name).Equals(name, StringComparison.Ordinal) || name is "." or "..")
            throw new InvalidDataException("The selected livery has an unsafe vehicle or folder name.");
        var libraryRoot = Path.GetFullPath(Root);
        var carRoot = Path.GetFullPath(Path.Combine(libraryRoot, carId));
        if (!Path.GetDirectoryName(carRoot)!.Equals(libraryRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The selected vehicle path is outside the CM-ACR library.");
        var target = Path.GetFullPath(Path.Combine(carRoot, name));
        if (!Path.GetDirectoryName(target)!.Equals(carRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The selected livery path is outside its CM-ACR vehicle folder.");
        return target;
    }

    static void EnsureGameClosed()
    {
        if (ProcessRunning("AssettoCorsaRally") || ProcessRunning("ACR-Win64-Shipping")) throw new InvalidOperationException("Close Assetto Corsa Rally before changing a livery.");
    }

    public static async Task<IReadOnlyList<LiveryPackage>> ImportAsync(IEnumerable<string> inputs, string? selectedCarId, IReadOnlyCollection<string> knownCars, string gameLiveryRoot, CancellationToken token = default)
    {
        var known = knownCars.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidates = new List<LiveryCandidate>(); var scratchRoots = new List<string>(); var created = new List<string>();
        try
        {
            foreach (var input in inputs)
            {
                token.ThrowIfCancellationRequested();
                if (Directory.Exists(input)) candidates.AddRange(AnalyzeFolder(input, selectedCarId, known, token));
                else if (File.Exists(input) && Path.GetExtension(input).ToLowerInvariant() is ".zip" or ".rar" or ".7z")
                {
                    var scratch = Path.Combine(Path.GetTempPath(), "CM-ACR-LiveryImport", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(scratch); scratchRoots.Add(scratch);
                    ExtractArchive(input, scratch, token); candidates.AddRange(AnalyzeFolder(scratch, selectedCarId, known, token));
                }
                else throw new InvalidDataException($"Unsupported livery source: {Path.GetFileName(input)}");
            }
            candidates = candidates.DistinctBy(x => $"{x.CarId}|{x.Sha256}", StringComparer.OrdinalIgnoreCase).ToList();
            if (candidates.Count == 0) throw new InvalidDataException("No valid ACR livery was found.");
            foreach (var c in candidates)
            {
                var target = Path.Combine(Root, c.CarId, c.Name);
                if (Directory.Exists(target) && !HashDirectory(target).Equals(c.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException($"A different library livery already uses the name {c.Name}; it was preserved.");
            }
            var current = Load(); var output = new List<LiveryPackage>();
            foreach (var c in candidates)
            {
                token.ThrowIfCancellationRequested();
                var package = current.FirstOrDefault(x => x.CarId.Equals(c.CarId, StringComparison.OrdinalIgnoreCase) && x.Sha256.Equals(c.Sha256, StringComparison.OrdinalIgnoreCase));
                var destination = Path.Combine(Root, c.CarId, c.Name);
                if (package is null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    if (!Directory.Exists(destination))
                    {
                        var staging = destination + ".incoming-" + Guid.NewGuid().ToString("N");
                        try { await CopyDirectoryAsync(c.Source, staging, token); if (!HashDirectory(staging).Equals(c.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("Livery files changed while being copied to the library."); Directory.Move(staging, destination); created.Add(destination); }
                        finally { if (Directory.Exists(staging)) try { Directory.Delete(staging, true); } catch { } }
                    }
                    package = new LiveryPackage { CarId = c.CarId, Name = c.Name, Author = c.Author, LibraryPath = destination, Sha256 = c.Sha256, ThumbnailPath = File.Exists(Path.Combine(destination, "icon.png")) ? Path.Combine(destination, "icon.png") : null };
                    current.Add(package);
                }
                else if (!Directory.Exists(package.LibraryPath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    if (!Directory.Exists(destination)) { var staging = destination + ".incoming-" + Guid.NewGuid().ToString("N"); try { await CopyDirectoryAsync(c.Source, staging, token); if (!HashDirectory(staging).Equals(c.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("Livery files changed while being copied to the library."); Directory.Move(staging, destination); created.Add(destination); } finally { if (Directory.Exists(staging)) try { Directory.Delete(staging, true); } catch { } } }
                    package.Name = c.Name; package.LibraryPath = destination; package.ThumbnailPath = File.Exists(Path.Combine(destination, "icon.png")) ? Path.Combine(destination, "icon.png") : null;
                }
                var installedPath = Path.Combine(gameLiveryRoot, package.CarId, Path.GetFileName(package.LibraryPath));
            if (Directory.Exists(installedPath) && HashDirectory(installedPath).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) { package.State = "installed"; package.InstalledPath = installedPath; }
                output.Add(package);
            }
            Save(current); return output;
        }
        catch { foreach (var path in created) if (Directory.Exists(path)) try { Directory.Delete(path, true); } catch { } throw; }
        finally { foreach (var scratch in scratchRoots) if (Directory.Exists(scratch)) try { Directory.Delete(scratch, true); } catch { } }
    }

    public static async Task InstallAsync(LiveryPackage package, string gameLiveryRoot, CancellationToken token = default)
    {
        EnsureGameClosed();
        if (!package.IsManaged) throw new InvalidOperationException("Save the selected ACR livery to the CM-ACR library before installing it.");
        var expectedLibraryPath = ResolveLibraryPath(package.CarId, package.Name);
        if (!Path.GetFullPath(package.LibraryPath).Equals(expectedLibraryPath, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library path does not match the selected livery.");
        if (!Directory.Exists(package.LibraryPath)) throw new DirectoryNotFoundException("The CM-ACR library copy is missing.");
        ValidateLiveryDirectory(package.LibraryPath);
        var carRoot = Path.Combine(gameLiveryRoot, package.CarId); Directory.CreateDirectory(carRoot);
        EnsureFreeSpace(package.LibraryPath, carRoot);
        var target = Path.Combine(carRoot, Path.GetFileName(package.LibraryPath));
        if (Directory.Exists(target))
        {
            if (HashDirectory(target).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) { package.State = "installed"; package.InstalledPath = target; Save(Load().Select(x => x.Id == package.Id ? package : x)); return; }
            throw new IOException("A different livery already occupies this ACR folder. The existing files were preserved.");
        }
        var staging = Path.Combine(carRoot, ".cmacr-incoming-" + Guid.NewGuid().ToString("N"));
        try
        {
            await CopyDirectoryAsync(package.LibraryPath, staging, token);
            if (!HashDirectory(staging).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library copy changed during installation.");
            Directory.Move(staging, target);
            package.State = "installed"; package.InstalledPath = target; package.DateInstalled = DateTime.Now;
            Save(Load().Select(x => x.Id == package.Id ? package : x));
        }
        finally { if (Directory.Exists(staging)) try { Directory.Delete(staging, true); } catch { } }
    }

    public static async Task ReinstallAsync(LiveryPackage package, string gameLiveryRoot, CancellationToken token = default)
    {
        if (!package.IsManaged || !Directory.Exists(package.LibraryPath)) throw new DirectoryNotFoundException("The CM-ACR library copy is missing.");
        EnsureGameClosed();
        var expectedLibraryPath = ResolveLibraryPath(package.CarId, package.Name);
        if (!Path.GetFullPath(package.LibraryPath).Equals(expectedLibraryPath, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library path does not match the selected livery.");
        ValidateLiveryDirectory(package.LibraryPath);
        var carRoot = Path.Combine(gameLiveryRoot, package.CarId); Directory.CreateDirectory(carRoot);
        EnsureFreeSpace(package.LibraryPath, carRoot);
        var target = Path.Combine(carRoot, package.Name); var staging = Path.Combine(carRoot, ".cmacr-incoming-" + Guid.NewGuid().ToString("N")); var backup = Path.Combine(carRoot, ".cmacr-backup-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(target) && !HashDirectory(target).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The installed livery was changed outside CM-ACR. Its files were preserved.");
        try
        {
            await CopyDirectoryAsync(package.LibraryPath, staging, token);
            if (!HashDirectory(staging).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("The CM-ACR library copy changed during reinstallation.");
            if (Directory.Exists(target)) Directory.Move(target, backup);
            try { Directory.Move(staging, target); }
            catch { if (Directory.Exists(backup)) Directory.Move(backup, target); throw; }
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            package.State = "installed"; package.InstalledPath = target; package.DateInstalled = DateTime.Now;
            Save(Load().Select(x => x.Id == package.Id ? package : x));
        }
        finally { if (Directory.Exists(staging)) try { Directory.Delete(staging, true); } catch { } }
    }

    static List<LiveryCandidate> AnalyzeFolder(string root, string? selectedCarId, HashSet<string> knownCars, CancellationToken token)
    {
        var jsonFiles = EnumerateSafeFiles(root).Where(x => Path.GetFileName(x).Equals("livery.json", StringComparison.OrdinalIgnoreCase)).Take(100).ToArray();
        if (jsonFiles.Length == 0) throw new InvalidDataException("No livery.json was found.");
        var results = new List<LiveryCandidate>();
        foreach (var jsonPath in jsonFiles)
        {
            token.ThrowIfCancellationRequested(); var source = Path.GetDirectoryName(jsonPath)!; ValidateLiveryDirectory(source);
            var relative = Path.GetRelativePath(root, source).Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
            var pathSegments = Path.GetFullPath(source).Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
            var explicitCars = relative.Concat(pathSegments).Where(knownCars.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (explicitCars.Length > 1) throw new InvalidDataException("The archive contains conflicting vehicle identifiers.");
            if (selectedCarId is not null && explicitCars.Length == 1 && !explicitCars[0].Equals(selectedCarId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"This livery identifies {explicitCars[0]}, not the selected vehicle {selectedCarId}. No files were installed.");
            var carId = selectedCarId ?? explicitCars.SingleOrDefault();
            if (carId is null || !knownCars.Contains(carId)) throw new InvalidDataException("The vehicle cannot be identified exactly. Select the matching vehicle before importing.");
            var hash = HashDirectory(source); var name = Path.GetFileName(source);
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith('_') || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new InvalidDataException("The livery folder name is not valid for ACR.");
            string? author = null;
            using (var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "livery.json"))))
                foreach (var key in new[] { "Author", "AuthorName", "Creator" }) if (doc.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())) { author = value.GetString(); break; }
            results.Add(new LiveryCandidate(carId, name, source, hash, author));
        }
        return results;
    }

    static void ExtractArchive(string archivePath, string destination, CancellationToken token)
    {
        using var archive = ArchiveFactory.OpenArchive(archivePath); long total = 0; var count = 0;
        foreach (var entry in archive.Entries.Where(x => !x.IsDirectory))
        {
            token.ThrowIfCancellationRequested(); if (++count > 3000 || entry.Size < 0 || entry.Size > 150L * 1024 * 1024 || (total += entry.Size) > 500L * 1024 * 1024) throw new InvalidDataException("The livery archive exceeds the safe import limits.");
            var key = entry.Key.Replace('\\', '/'); var parts = key.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (key.StartsWith('/') || parts.Any(x => x is "." or ".." || x.Contains(':') || x.StartsWith('.'))) throw new InvalidDataException("The archive contains an unsafe path.");
            var target = Path.GetFullPath(Path.Combine(destination, Path.Combine(parts)));
            if (!target.StartsWith(Path.GetFullPath(destination) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The archive contains an unsafe path.");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input = entry.OpenEntryStream(); using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None); input.CopyTo(output);
        }
    }
    static void ValidateLiveryDirectory(string path)
    {
        var json = Path.Combine(path, "livery.json"); var albedo = Path.Combine(path, "body_livery_albedo.dds");
        if (!File.Exists(json) || !File.Exists(albedo)) throw new InvalidDataException("The livery is incomplete: livery.json and body_livery_albedo.dds are required.");
        using (JsonDocument.Parse(File.ReadAllText(json))) { }
        var files = EnumerateSafeFiles(path).ToArray(); if (files.Length > 64 || files.Sum(x => new FileInfo(x).Length) > 150L * 1024 * 1024) throw new InvalidDataException("The livery exceeds ACR file-count or size limits.");
        foreach (var texture in files.Where(x => Path.GetExtension(x).Equals(".dds", StringComparison.OrdinalIgnoreCase))) ValidateDds(texture);
    }
    static void ValidateDds(string path)
    {
        using var dds = File.OpenRead(path); Span<byte> header = stackalloc byte[128];
        try { dds.ReadExactly(header); } catch { throw new InvalidDataException($"Invalid DDS texture: {Path.GetFileName(path)}"); }
        if (header[0] != (byte)'D' || header[1] != (byte)'D' || header[2] != (byte)'S' || header[3] != (byte)' ' || BitConverter.ToInt32(header.Slice(4, 4)) != 124) throw new InvalidDataException($"Invalid DDS texture: {Path.GetFileName(path)}");
        var height = BitConverter.ToInt32(header.Slice(12, 4)); var width = BitConverter.ToInt32(header.Slice(16, 4));
        if (width is < 1 or > 4096 || height is < 1 or > 4096 || (width & (width - 1)) != 0 || (height & (height - 1)) != 0)
            throw new InvalidDataException($"Unsupported DDS dimensions: {Path.GetFileName(path)}");
    }
    static void EnsureFreeSpace(string source, string destination)
    {
        var required = EnumerateSafeFiles(source).Sum(path => new FileInfo(path).Length);
        var driveRoot = Path.GetPathRoot(Path.GetFullPath(destination));
        if (!string.IsNullOrWhiteSpace(driveRoot) && new DriveInfo(driveRoot).AvailableFreeSpace < required + 8L * 1024 * 1024) throw new IOException("Insufficient disk space for the livery installation.");
    }
    static string HashDirectory(string path)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in EnumerateSafeFiles(path).Order(StringComparer.OrdinalIgnoreCase))
        {
            var relative = Path.GetRelativePath(path, file).Replace('\\', '/'); hash.AppendData(System.Text.Encoding.UTF8.GetBytes(relative));
            using var stream = File.OpenRead(file); var digest = SHA256.HashData(stream); hash.AppendData(digest);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    static async Task CopyDirectoryAsync(string source, string destination, CancellationToken token)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in EnumerateSafeFiles(source))
        {
            token.ThrowIfCancellationRequested(); var relative = Path.GetRelativePath(source, file); var target = Path.Combine(destination, relative); Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await using var input = File.OpenRead(file); await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 128 * 1024, true); await input.CopyToAsync(output, token);
        }
    }
    static IEnumerable<string> EnumerateSafeFiles(string root)
    {
        var pending = new Stack<string>(); pending.Push(root);
        while (pending.Count > 0)
        {
            var directory = pending.Pop(); if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Livery folders containing links or junctions cannot be imported.");
            foreach (var child in Directory.EnumerateDirectories(directory)) pending.Push(child);
            foreach (var file in Directory.EnumerateFiles(directory))
            { if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Livery folders containing links or junctions cannot be imported."); yield return file; }
        }
    }
    static bool ProcessRunning(string name)
    {
        try
        {
            foreach (var process in System.Diagnostics.Process.GetProcesses())
            {
                using (process)
                {
                    try { var processName = process.ProcessName; if (processName.Equals(name, StringComparison.OrdinalIgnoreCase) || processName.StartsWith("AssettoCorsaRally", StringComparison.OrdinalIgnoreCase)) return true; }
                    catch { }
                }
            }
        }
        catch { }
        return false;
    }
    sealed record LiveryCandidate(string CarId, string Name, string Source, string Sha256, string? Author);
}
