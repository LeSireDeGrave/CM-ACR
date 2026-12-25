namespace CMACR.Models;

public sealed record LiveryCard(LiveryPackage Package, string Name, string VehicleName, string AuthorLabel, string StateLabel, string AddedLabel, string InstalledLabel, string SourceLabel, string FavoriteLabel, string? ThumbnailPath, bool CanInstall, bool CanUninstall, bool CanBackup, bool CanReinstall, bool CanDelete)
{
    public bool HasThumbnail => !string.IsNullOrWhiteSpace(ThumbnailPath) && File.Exists(ThumbnailPath);
}
