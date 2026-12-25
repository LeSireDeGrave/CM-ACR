namespace CMACR.Models;

public sealed class LiveryPackage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CarId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Author { get; set; }
    public string LibraryPath { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string? ThumbnailPath { get; set; }
    public DateTime? DateAdded { get; set; } = DateTime.Now;
    public DateTime? DateInstalled { get; set; }
    public bool IsFavorite { get; set; }
    public string State { get; set; } = "Non installé";
    public bool IsManaged { get; set; } = true;
    public string? InstalledPath { get; set; }
}
