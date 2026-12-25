using System.Text.Json.Serialization;

namespace CMACR.Models;
public sealed record SetupEntry(string CarName, string FriendlyCarName, string Name, string Author, string Surface, string Stage, string GameVersion, string ExportedAt, string SourceFile, string RawJson)
{
    public SetupOrigin Origin { get; init; } = SetupOrigin.CmLibrary;
    public bool AuthorIsExporter { get; init; }
    [JsonIgnore] public bool HasVehicleImage => MainWindow.VehicleAssetName(CarName) is not null;
    [JsonIgnore] public string OriginLabel => LocalizationService.Get(Origin switch { SetupOrigin.AcrPersonal => "setup.origin.personal", SetupOrigin.AcrOriginal => "setup.origin.original", _ => "setup.origin.library" });
    [JsonIgnore] public bool HasDecodedParameters
    {
        get
        {
            if (Origin != SetupOrigin.CmLibrary) return false;
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(RawJson);
                return doc.RootElement.TryGetProperty("Properties", out var properties) && properties.ValueKind == System.Text.Json.JsonValueKind.Object && properties.EnumerateObject().Any();
            }
            catch { return false; }
        }
    }
    public string Summary => $"{FriendlyCarName}  ·  {Name}";
    [JsonIgnore] public string NameLabel => string.IsNullOrWhiteSpace(Name) ? LocalizationService.Get("setup.name.none") : Name;
    [JsonIgnore] public string SurfaceLabel => string.IsNullOrWhiteSpace(Surface) ? LocalizationService.Get("setup.surface.none") : LocalizationService.Get("setup.surface", Surface);
    [JsonIgnore] public string StageLabel => string.IsNullOrWhiteSpace(Stage) ? LocalizationService.Get("setup.stage.none") : LocalizationService.Get("setup.stage", Stage);
    [JsonIgnore] public string RallyLabel
    {
        get
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(RawJson);
                foreach (var key in new[] { "Rally", "RallyName", "Event", "EventName" })
                    if (doc.RootElement.TryGetProperty(key, out var value) && !string.IsNullOrWhiteSpace(value.ToString())) return LocalizationService.Get("setup.rally", value.ToString());
            }
            catch { }
            return LocalizationService.Get("setup.rally.none");
        }
    }
    [JsonIgnore] public string AuthorLabel => string.IsNullOrWhiteSpace(Author) ? LocalizationService.Get("setup.author.none") : LocalizationService.Get(AuthorIsExporter ? "setup.exporter" : "setup.author", Author);
    [JsonIgnore] public string GameVersionLabel => string.IsNullOrWhiteSpace(GameVersion) ? LocalizationService.Get("setup.gameversion.none") : LocalizationService.Get("setup.gameversion", GameVersion);
    [JsonIgnore] public string AddedLabel => DateAdded == DateTime.MinValue ? LocalizationService.Get("setup.date.none") : LocalizationService.Get("stage.added", DateAdded);
    [JsonIgnore] public string ExportedLabel => DateTime.TryParse(ExportedAt, LocalizationService.Culture, out var date) ? LocalizationService.Get("setup.exported", date) : LocalizationService.Get("setup.export.none");
    [JsonIgnore] public string StateLabel => Origin == SetupOrigin.AcrPersonal ? LocalizationService.Get("setup.state.personal") : LocalizationService.Get("setup.unverified");
    [JsonIgnore] public string FavoriteLabel => IsFavorite ? "★" : "☆";
    public string LocalJsonPath { get; set; } = "";
    public DateTime DateAdded { get; init; } = DateTime.Now;
    public bool IsFavorite { get; set; }
    public string ParametersSummary
    {
        get
        {
            if (Origin == SetupOrigin.AcrPersonal) return LocalizationService.Get("setup.parameters.unqualified");
            using var doc = System.Text.Json.JsonDocument.Parse(RawJson);
            if (!doc.RootElement.TryGetProperty("Properties", out var props) || props.ValueKind != System.Text.Json.JsonValueKind.Object) return LocalizationService.Get("setup.no.parameters");
            return string.Join("\n", props.EnumerateObject().Select(p => $"{p.Name}: {p.Value}"));
        }
    }
}

public enum SetupOrigin { CmLibrary, AcrPersonal, AcrOriginal }
