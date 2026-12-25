using SharpCompress.Archives.Rar;
using System.Security.Cryptography;
using CMACR.Services;

var path = args[0];
if (args.Length > 1 && args[1] == "import-to-library")
{
    var package = StageArchiveAnalyzer.Analyze(path);
    var library = StageLibraryService.Load();
    var existing = library.FirstOrDefault(x => x.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase));
    await StageLibraryService.StoreAsync(package, existing);
    if (existing is not null) library.Remove(existing);
    var game = GameDiscovery.Scan();
    await StageLibraryService.RefreshStateAsync(package, game.ModsPath);
    library.Insert(0, package); StageLibraryService.Save(library);
    Console.WriteLine($"Added to CM-ACR library: {package.Name}\nArchive copy: {package.ArchivePath}\nState: {package.State}\nVersion: {package.Version}");
    return;
}
using var archive = RarArchive.Open(path);
Console.WriteLine($"Count={archive.Entries.Count}");
foreach (var entry in archive.Entries)
{
    Console.WriteLine($"{(entry.IsDirectory ? "D" : "F")}\t{entry.Size}\t{entry.Key}");
    if (!entry.IsDirectory && (entry.Key.EndsWith(".ucas", StringComparison.OrdinalIgnoreCase) || entry.Key.EndsWith(".utoc", StringComparison.OrdinalIgnoreCase) || entry.Key.EndsWith(".pak", StringComparison.OrdinalIgnoreCase)))
    {
        using var stream = entry.OpenEntryStream();
        var digest = Convert.ToHexString(SHA256.HashData(stream));
        Console.WriteLine($"  verified-readable SHA256={digest}");
    }
    if (entry.Key.EndsWith(".CREDITS.md", StringComparison.OrdinalIgnoreCase))
    {
        using var stream = entry.OpenEntryStream();
        using var reader = new StreamReader(stream);
        Console.WriteLine("--- CREDITS ---\n" + reader.ReadToEnd());
    }
}
