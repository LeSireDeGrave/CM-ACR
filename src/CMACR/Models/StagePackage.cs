using System.Text.Json.Serialization;

namespace CMACR.Models;
public sealed record StageFile(string Name, long Size, string ArchivePath, bool Shared, string Sha256);
public sealed class StagePackage
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ArchivePath { get; set; }
    public string OriginalPath { get; set; } = "";
    public required string ArchiveRoot { get; init; }
    public required IReadOnlyList<StageFile> Files { get; init; }
    public string? Credits { get; init; }
    public string State { get; set; } = "Non installé";
    [JsonIgnore] public string DisplayState => State switch
    {
        "Installé" => LocalizationService.Get("state.installed"),
        "Non installé" => LocalizationService.Get("state.notinstalled"),
        "Désactivé" => LocalizationService.Get("state.disabled"),
        "Fichiers manquants" => LocalizationService.Get("state.missing"),
        "Modifié extérieurement" => LocalizationService.Get("livery.state.modified"),
        "Opération en cours…" => LocalizationService.Get("state.running"),
        "Dossier du jeu requis" => LocalizationService.Get("state.gamefolder"),
        _ when State.StartsWith("À qualifier", StringComparison.OrdinalIgnoreCase) => LocalizationService.Get("stage.qualification.state"),
        _ when State.StartsWith("Incompatible", StringComparison.OrdinalIgnoreCase) => LocalizationService.Get("state.incompatible"),
        _ when State.StartsWith("Doublon", StringComparison.OrdinalIgnoreCase) => LocalizationService.Get("state.duplicate"),
        _ when State.StartsWith("État non vérifié", StringComparison.OrdinalIgnoreCase) => LocalizationService.Get("state.unverified"),
        _ => State
    };
    public DateTime DateAdded { get; set; } = DateTime.Now;
    public DateTime? DateInstalled { get; set; }
    public DateTime? LastInstalled { get; set; }
    public DateTime? LastUpdated { get; set; }
    public string? Version { get; set; }
    public bool IsFavorite { get; set; }
    public string? ThumbnailPath { get; set; }
    public string? InstallDirectory { get; set; }
    public string? DisabledDirectory { get; set; }
    public string? CatalogWarning { get; set; }
    public string Compatibility { get; set; } = "Compatible";
    public string QualificationCode { get; set; } = "ambiguous";
    public IReadOnlyList<string> UnqualifiedFiles { get; set; } = [];
    [JsonIgnore] public bool IsInstallable => Compatibility == "Compatible" && Files is { Count: > 0 };
    [JsonIgnore] public bool CanInstall => IsInstallable && (State is "Non installé" or "Fichiers manquants");
    [JsonIgnore] public bool CanRepair => IsInstallable && (State is "Installé" or "Fichiers manquants" or "Modifié extérieurement");
    [JsonIgnore] public bool CanActivate => IsInstallable && State == "Désactivé";
    [JsonIgnore] public bool CanDeactivate => IsInstallable && State == "Installé";
    [JsonIgnore] public bool CanUninstall => IsInstallable && (State is "Installé" or "Désactivé" or "Fichiers manquants");
    [JsonIgnore] public string QualificationLabel => LocalizationService.Get("stage.qualification.files", UnqualifiedFiles.Count);
    [JsonIgnore] public string DisplayWarning => Compatibility == "À qualifier" ? LocalizationService.Get("stage.qualification." + QualificationCode) : CatalogWarning ?? "";
    [JsonIgnore] public bool HasDisplayWarning => !string.IsNullOrWhiteSpace(DisplayWarning);
    [JsonIgnore] public string AddedLabel => LocalizationService.Get("stage.added", DateAdded);
    [JsonIgnore] public string InstalledLabel => DateInstalled is null ? LocalizationService.Get("stage.install.none") : LocalizationService.Get("stage.installed.label", DateInstalled);
    [JsonIgnore] public string LastInstalledLabel => LastInstalled is null ? LocalizationService.Get("stage.lastinstall.none") : LocalizationService.Get("stage.lastinstalled", LastInstalled);
    [JsonIgnore] public string UpdatedLabel => LastUpdated is null ? LocalizationService.Get("stage.update.none") : LocalizationService.Get("stage.updated", LastUpdated);
    [JsonIgnore] public string VersionLabel => string.IsNullOrWhiteSpace(Version) ? LocalizationService.Get("stage.version.none") : LocalizationService.Get("stage.version", Version);
    [JsonIgnore] public string FavoriteLabel => IsFavorite ? "★" : "☆";
    [JsonIgnore] public string FileCountLabel => IsInstallable ? LocalizationService.Get("stage.files", Files.Count) : LocalizationService.Get("stage.qualification.files", UnqualifiedFiles.Count);
    public IEnumerable<StageFile> StageFiles => Files.Where(f => !f.Shared);
    public IEnumerable<StageFile> SharedFiles => Files.Where(f => f.Shared);
    public string Details => $"Ajouté : {DateAdded:g}  ·  {State}" + (DateInstalled is null ? "" : $"  ·  Installé : {DateInstalled:g}") + (LastUpdated is null ? "" : $"  ·  Modifié : {LastUpdated:g}") + (Version is null ? "" : $"  ·  {Version}") + $"\n{(IsInstallable ? Files.Count : UnqualifiedFiles.Count)} fichiers Unreal · archive : {Path.GetFileName(ArchivePath)}" + (string.IsNullOrWhiteSpace(DisplayWarning) ? "" : $"\n{DisplayWarning}");
}
