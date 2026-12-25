using System.Collections.ObjectModel;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Reflection;
using System.Globalization;
using System.IO.Compression;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using CMACR.Models;
using CMACR.Services;

namespace CMACR;
public partial class MainWindow : Window
{
    sealed record NavigationState(string Page, string? VehicleId, string Search, double ScrollY, int VehicleFilter, int LiveryFilter, int LiverySort, int StageFilter, int StageSort, int SetupFilter, int SetupSort);
    readonly ObservableCollection<SetupEntry> entries = new();
    readonly List<SetupEntry> acrPersonalSetups = [];
    readonly ObservableCollection<StagePackage> stagePackages = new();
    readonly ObservableCollection<LanguageOption> languageOptions = new();
    List<LiveryCard> currentLiveryCards = [];
    string? selectedVehicleId;
    readonly Stack<NavigationState> navigationHistory = new();
    static readonly ConcurrentDictionary<string, Bitmap> vehicleImages = new(StringComparer.OrdinalIgnoreCase);
    static readonly IReadOnlyDictionary<string, string> vehicleNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["AlfaRomeoGTA1300"] = "Alfa Romeo GTA 1300", ["AlpineA110"] = "Alpine A110", ["AudiQuattroGr4"] = "Audi Quattro Gr.4",
        ["CitroenXsaraWRC"] = "Citroën Xsara WRC", ["Fiat124Abarth"] = "Fiat 124 Abarth", ["Fiat131Abarth"] = "Fiat 131 Abarth",
        ["HyundaiI20NRally2"] = "Hyundai i20 N Rally2", ["LanciaDeltaIntegraleEvo"] = "Lancia Delta Integrale Evo", ["LanciaDeltaS4"] = "Lancia Delta S4",
        ["LanciaDeltaS4Evo2"] = "Lancia Delta S4 Evo 2", ["LanciaFulviaHF"] = "Lancia Fulvia HF", ["LanciaRally037Evo2"] = "Lancia Rally 037 Evo 2",
        ["LanciaStratosHF"] = "Lancia Stratos HF", ["MiniCooperS1275"] = "Mini Cooper S 1275", ["Peugeot206"] = "Peugeot 206",
        ["Peugeot208Rally4"] = "Peugeot 208 Rally4", ["Peugeot306IIMaxiKitCar"] = "Peugeot 306 II Maxi Kit Car", ["SkodaFabiaRSRally2"] = "Škoda Fabia RS Rally2",
        ["SubaruImprezaS3"] = "Subaru Impreza S3", ["VWPoloGTIR5"] = "Volkswagen Polo GTI R5"
    };
    GameInfo game = GameDiscovery.Scan();
    readonly string catalogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "setups.json");
    readonly string stageCatalogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "stage-archives.json");
    string page = "home";
    int themeIndex = 2;
    string ThemeSettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "settings.json");
    public MainWindow()
    {
        InitializeComponent(); Items.ItemsSource = entries;
        AddHandler(KeyDownEvent, OnWindowKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Title = LocalizationService.Get("window.title");
        LanguageItems.ItemsSource = languageOptions;
        RefreshLanguageMenu();
        LanguageButton.Content = $"🌐 {LocalizationService.Current.Code} ▾";
        LocalizationService.Changed += OnLanguageChanged;
        themeIndex = LoadThemePreference(); ApplyTheme();
        Greeting.Text = LocalizationService.Get("home.ready");
        StageItems.ItemsSource = stagePackages; LoadCatalog(); LoadPersonalSetups(); LoadStageCatalog(); LiveryLibraryService.RefreshCatalog(Path.Combine(game.UserDataPath, "Liveries")); RefreshStageView(); _ = RefreshStageStatesAsync(); UpdateGameStatus(); UpdateStageDestination();
        DragDrop.SetAllowDrop(this, true); AddHandler(DragDrop.DropEvent, OnDrop);
        AddHandler(DragDrop.DragOverEvent, (_, e) => { e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; });
        DragDrop.SetAllowDrop(VehicleDetailPanel, true); VehicleDetailPanel.AddHandler(DragDrop.DragOverEvent, VehicleDragOver); VehicleDetailPanel.AddHandler(DragDrop.DropEvent, VehicleDrop);
        Search.Text = ""; RefreshVehicleView();
    }
    void RefreshLanguageMenu()
    {
        languageOptions.Clear();
        foreach (var language in LocalizationService.Languages)
            languageOptions.Add(new LanguageOption(language.Culture, language.Code, language.NativeName, language.Flag, language.Culture == LocalizationService.CultureName));
    }
    void OnLanguageChanged()
    {
        Title = LocalizationService.Get("window.title");
        LanguageButton.Content = $"🌐 {LocalizationService.Current.Code} ▾";
        RefreshLanguageMenu();
        if (page == "home") Greeting.Text = LocalizationService.Get("home.ready");
        if (page != "home") Show(page, "", "");
        RefreshStageView(); ApplySetupView(); RefreshVehicleView(); UpdateGameStatus(); UpdateStageDestination();
    }
    void ToggleLanguageMenu(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => LanguagePopup.IsOpen = !LanguagePopup.IsOpen;
    void ChooseLanguage(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { Tag: string culture }) return;
        LocalizationService.SetLanguage(culture);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ThemeSettingsPath)!);
            var settings = File.Exists(ThemeSettingsPath) ? JsonNode.Parse(File.ReadAllText(ThemeSettingsPath)) as JsonObject ?? new JsonObject() : new JsonObject();
            settings["Language"] = culture;
            File.WriteAllText(ThemeSettingsPath, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
        LanguagePopup.IsOpen = false;
    }
    int LoadThemePreference()
    {
        try
        {
            if (File.Exists(ThemeSettingsPath) && JsonDocument.Parse(File.ReadAllText(ThemeSettingsPath)).RootElement.TryGetProperty("ThemeIndex", out var saved) && saved.TryGetInt32(out var index) && index is >= 0 and <= 2) return index;
        }
        catch { }
        return 2;
    }
    Window CreateDialog(string title, double width = 540)
    {
        var variant = themeIndex == 1 ? ThemeVariant.Light : themeIndex == 2 ? ThemeVariant.Dark : Application.Current?.ActualThemeVariant ?? ThemeVariant.Dark;
        return new Window { Title = title, Width = width, MinWidth = 340, MaxWidth = 900, SizeToContent = Avalonia.Controls.SizeToContent.Height, MaxHeight = 850, CanResize = false, RequestedThemeVariant = variant, WindowStartupLocation = WindowStartupLocation.CenterOwner };
    }
    static void SetDialogContent(Window dialog, Control content)
    {
        dialog.Content = new Border { Classes = { "dialog-surface" }, Margin = new Thickness(12), Padding = new Thickness(20), Child = new ScrollViewer { VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = content } };
    }
    void SaveThemePreference()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ThemeSettingsPath)!);
            var settings = File.Exists(ThemeSettingsPath) ? JsonNode.Parse(File.ReadAllText(ThemeSettingsPath)) as JsonObject ?? new JsonObject() : new JsonObject();
            settings["ThemeIndex"] = themeIndex;
            File.WriteAllText(ThemeSettingsPath, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
    public static string DisplayCarName(string id, string? provided = null)
    {
        if (vehicleNames.TryGetValue(id, out var name)) return name;
        if (!string.IsNullOrWhiteSpace(provided) && !string.Equals(provided, id, StringComparison.OrdinalIgnoreCase)) return provided;
        return System.Text.RegularExpressions.Regex.Replace(id, "(?<=[a-z0-9])(?=[A-Z])", " ").Trim();
    }
    public static string? VehicleAssetName(string id)
    {
        if (id.Equals("AlpineA110", StringComparison.OrdinalIgnoreCase)) return "vehicle-alpine.png";
        if (id.Equals("AudiQuattroGr4", StringComparison.OrdinalIgnoreCase)) return "vehicle-audi.png";
        if (id.Equals("LanciaStratosHF", StringComparison.OrdinalIgnoreCase)) return "vehicle-lancia-stratos.png";
        if (id.Equals("SkodaFabiaRSRally2", StringComparison.OrdinalIgnoreCase)) return "vehicle-skoda.png";
        if (id.Equals("SubaruImprezaS3", StringComparison.OrdinalIgnoreCase)) return "vehicle-subaru.png";
        return null;
    }
    static Bitmap? VehicleImage(string id)
    {
        var asset = VehicleAssetName(id);
        return asset is null ? null : vehicleImages.GetOrAdd(asset, name => new Bitmap(AssetLoader.Open(new Uri($"avares://CM-ACR/Assets/{name}"))));
    }
    void RefreshVehicleView()
    {
        if (VehicleItems is null) return;
        var query = Search?.Text?.Trim() ?? "";
        var libraryPackages = LiveryLibraryService.Load();
        var cards = vehicleNames.Keys.Concat(game.Cars).Distinct(StringComparer.OrdinalIgnoreCase).Select(id =>
        {
            var display = DisplayCarName(id);
            var liveryRoot = Path.Combine(game.UserDataPath, "Liveries", id);
            var liveryCount = Directory.Exists(liveryRoot) ? Directory.GetDirectories(liveryRoot).Count(d => !Path.GetFileName(d).StartsWith('_') && !Path.GetFileName(d).StartsWith(".cmacr-", StringComparison.OrdinalIgnoreCase)) : 0;
            var setupCount = entries.Concat(acrPersonalSetups).Count(e => string.Equals(e.CarName, id, StringComparison.OrdinalIgnoreCase) || string.Equals(e.FriendlyCarName, display, StringComparison.OrdinalIgnoreCase));
            var libraryCount = libraryPackages.Count(x => x.CarId.Equals(id, StringComparison.OrdinalIgnoreCase));
            return new VehicleTile(id, display, liveryCount, setupCount, VehicleImage(id), page == "garage", libraryCount);
        });
        if (!string.IsNullOrWhiteSpace(query)) cards = cards.Where(x => x.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Id.Contains(query, StringComparison.OrdinalIgnoreCase));
        if (VehicleFilter?.SelectedIndex == 1) cards = cards.Where(x => x.LiveryCount > 0);
        else if (VehicleFilter?.SelectedIndex == 2) cards = cards.Where(x => x.SetupCount > 0);
        VehicleItems.ItemsSource = cards.ToArray();
    }
    void RefreshLiveryCollection()
    {
        if (selectedVehicleId is null) return;
        var carId = selectedVehicleId; var root = Path.Combine(game.UserDataPath, "Liveries");
        var packages = LiveryLibraryService.RefreshForCar(carId, root);
        IEnumerable<LiveryCard> cards = packages.Select(package => new LiveryCard(package, package.Name, DisplayCarName(package.CarId),
            string.IsNullOrWhiteSpace(package.Author) ? LocalizationService.Get("livery.author.unknown") : LocalizationService.Get("livery.author", package.Author),
            LocalizationService.Get(package.State switch { "installed" => "state.installed", "modified" => "livery.state.modified", "missing" => "state.missing", _ => "state.notinstalled" }),
            package.DateAdded is { } added ? LocalizationService.Get("livery.date.added", added.ToString("d", LocalizationService.Culture)) : LocalizationService.Get("livery.date.unknown"),
            package.DateInstalled is { } installed ? LocalizationService.Get("livery.date.installed", installed.ToString("d", LocalizationService.Culture)) : package.State == "installed" ? LocalizationService.Get("livery.date.installed.unknown") : LocalizationService.Get("livery.date.notinstalled"),
            LocalizationService.Get(package.IsManaged ? "livery.origin.library" : "livery.origin.acr"), package.IsFavorite ? "★" : "☆", package.ThumbnailPath,
            package.IsManaged && package.State == "not-installed", package.IsManaged && package.State == "installed"));
        var query = Search.Text?.Trim() ?? "";
        if (query.Length > 0) cards = cards.Where(x => $"{x.Name} {x.VehicleName} {x.SourceLabel} {x.StateLabel}".Contains(query, StringComparison.CurrentCultureIgnoreCase));
        if (LiveryFilter?.SelectedIndex == 1) cards = cards.Where(x => x.Package.State == "installed");
        else if (LiveryFilter?.SelectedIndex == 2) cards = cards.Where(x => x.Package.State == "not-installed");
        else if (LiveryFilter?.SelectedIndex == 3) cards = cards.Where(x => x.Package.IsFavorite);
        cards = LiverySort?.SelectedIndex switch
        {
            1 => cards.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase),
            2 => cards.OrderByDescending(x => x.Package.DateInstalled),
            _ => cards.OrderByDescending(x => x.Package.DateAdded)
        };
        var result = cards.ToArray(); currentLiveryCards = result.ToList(); LiveryCollectionTitle.Text = DisplayCarName(carId); LiveryCollectionSubtitle.Text = LocalizationService.Get("livery.collection.count", result.Length);
        LiveryItems.ItemsSource = result; LiveryEmptyState.IsVisible = result.Length == 0;
    }
    void LoadCatalog()
    {
        try { if (File.Exists(catalogPath)) foreach (var e in JsonSerializer.Deserialize<List<SetupEntry>>(File.ReadAllText(catalogPath)) ?? []) entries.Add(e with { FriendlyCarName = DisplayCarName(e.CarName, e.FriendlyCarName) }); } catch { }
    }
    void LoadPersonalSetups()
    {
        acrPersonalSetups.Clear();
        try { if (game.SaveExists) acrPersonalSetups.AddRange(AcrSetupSaveReader.ReadPersonalSetups(game.SavePath)); }
        catch { }
    }
    void LoadStageCatalog()
    {
        try
        {
            foreach (var package in StageLibraryService.Load().OrderByDescending(x => x.DateAdded)) stagePackages.Add(package);
            if (stagePackages.Count == 0 && File.Exists(stageCatalogPath))
                foreach (var path in JsonSerializer.Deserialize<List<string>>(File.ReadAllText(stageCatalogPath)) ?? [])
                    if (File.Exists(path)) try { stagePackages.Add(StageArchiveAnalyzer.Analyze(path)); } catch { }
        } catch { }
    }
    void SaveStageCatalog() => StageLibraryService.Save(stagePackages);
    async Task RefreshStageStatesAsync()
    {
        foreach (var package in stagePackages)
            try { await StageLibraryService.RefreshStateAsync(package, game.ModsPath); } catch { package.State = "État non vérifié"; }
        SaveStageCatalog();
        RefreshStageView();
    }
    void RefreshStageView()
    {
        if (StageItems is null) return;
        IEnumerable<StagePackage> view = stagePackages;
        var query = Search?.Text?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(query)) view = view.Where(p => $"{p.Name} {p.Credits} {p.State} {p.Version}".Contains(query, StringComparison.OrdinalIgnoreCase));
        if (StageFilter?.SelectedIndex == 1) view = view.Where(p => p.State.StartsWith("Installé", StringComparison.OrdinalIgnoreCase));
        else if (StageFilter?.SelectedIndex == 2) view = view.Where(p => p.State == "Non installé");
        else if (StageFilter?.SelectedIndex == 3) view = view.Where(p => p.IsFavorite);
        else if (StageFilter?.SelectedIndex == 4) view = view.Where(p => p.State == "Désactivé");
        view = StageSort?.SelectedIndex switch
        {
            1 => view.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase),
            2 => view.OrderByDescending(p => p.DateInstalled),
            3 => view.OrderByDescending(p => p.LastUpdated),
            _ => view.OrderByDescending(p => p.DateAdded)
        };
        StageItems.ItemsSource = view.ToArray();
    }
    void StageViewChanged(object? sender, SelectionChangedEventArgs e) => RefreshStageView();
    void SetupViewChanged(object? sender, SelectionChangedEventArgs e) => ApplySetupView();
    void ApplySetupView()
    {
        if (Items is null || Search is null) return;
        IEnumerable<SetupEntry> view = entries.Concat(acrPersonalSetups);
        var q = Search.Text?.Trim() ?? "";
        if (!string.IsNullOrEmpty(q)) view = view.Where(x => $"{x.CarName} {x.FriendlyCarName} {x.Name} {x.Surface} {x.Stage}".Contains(q, StringComparison.OrdinalIgnoreCase));
        if (SetupFilter?.SelectedIndex == 1) view = view.Where(x => x.IsFavorite);
        view = SetupSort?.SelectedIndex switch
        {
            1 => view.OrderBy(x => x.FriendlyCarName, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase),
            2 => view.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase),
            _ => view.OrderByDescending(x => x.DateAdded)
        };
        var result = view.ToArray(); Items.ItemsSource = result; RefreshVehicleView();
        EmptyState.IsVisible = page == "setups" && result.Length == 0;
    }
    void OpenModuleGameFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var path = page switch
        {
            "rallies" => game.ModsPath,
            "liveries" => Path.Combine(game.UserDataPath, "Liveries", selectedVehicleId ?? ""),
            "garage" when selectedVehicleId is not null => Path.Combine(game.UserDataPath, "Liveries", selectedVehicleId),
            "setups" => Path.GetDirectoryName(game.SavePath),
            _ => null
        };
        OpenFolder(path, create: false);
    }
    void OpenModuleLibraryFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var category = page switch { "rallies" => "Rallies", "liveries" => "Liveries", "setups" => "Setups", _ => "" };
        if (category.Length > 0) OpenFolder(Path.Combine(StageLibraryService.Root, category), create: true);
    }
    void OpenFolder(string? path, bool create)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path)) { DropStatus.Text = LocalizationService.Get("folder.missing"); return; }
            if (create) Directory.CreateDirectory(path);
            if (!Directory.Exists(path)) { DropStatus.Text = LocalizationService.Get("folder.missing"); return; }
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception ex) { DropStatus.Text = LocalizationService.Get("folder.open.failed", ex.Message); }
    }
    void UpdateStageDestination() => StageDestination.Text = game.ModsPath is null ? LocalizationService.Get("stage.destination.missing") : LocalizationService.Get("stage.destination", game.ModsPath);
    void SaveCatalog()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(catalogPath)!);
        File.WriteAllText(catalogPath, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
    }
    string SetupLibraryRoot => Path.Combine(StageLibraryService.Root, "Setups");
    void ImportSetupJson(string path)
    {
        var parsed = SetupReader.Read(path);
        Directory.CreateDirectory(SetupLibraryRoot);
        var id = Guid.NewGuid().ToString("N");
        var localCopy = Path.Combine(SetupLibraryRoot, id + Path.GetExtension(path));
        File.Copy(path, localCopy, false);
        foreach (var item in parsed)
            entries.Add(item with { FriendlyCarName = DisplayCarName(item.CarName, item.FriendlyCarName), LocalJsonPath = localCopy, DateAdded = DateTime.Now });
        SaveCatalog();
    }
    async void InspectSetup(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SetupEntry item }) return;
        var dialog = CreateDialog(LocalizationService.Get("setup.details.title"), 760);
        var content = new StackPanel { Spacing = 13 };
        content.Children.Add(new TextBlock { Text = item.Summary, FontSize = 21, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        content.Children.Add(new TextBlock { Text = $"{item.OriginLabel}\n{item.StageLabel}\n{item.SurfaceLabel}\n{item.AuthorLabel}\n{item.GameVersionLabel}\n{item.AddedLabel}\n{item.ExportedLabel}", Classes = { "muted" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        if (item.Origin == SetupOrigin.AcrPersonal)
            content.Children.Add(new Border { Classes = { "card" }, Padding = new Thickness(14), Child = new TextBlock { Text = item.ParametersSummary, TextWrapping = Avalonia.Media.TextWrapping.Wrap } });
        else
        {
            var parameters = ReadSetupParameters(item);
            foreach (var group in parameters.GroupBy(x => x.CategoryKey))
            {
                var section = new StackPanel { Spacing = 4 };
                section.Children.Add(new TextBlock { Text = LocalizationService.Get(group.Key), FontSize = 16, FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Thickness(0, 7, 0, 3) });
                foreach (var parameter in group)
                {
                    var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                    row.Children.Add(new TextBlock { Text = parameter.Label, TextWrapping = Avalonia.Media.TextWrapping.Wrap, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
                    var value = new Border { Classes = { "card" }, Padding = new Thickness(10, 5), Child = new TextBlock { Text = parameter.Value, FontWeight = Avalonia.Media.FontWeight.SemiBold, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MaxWidth = 280 } };
                    Grid.SetColumn(value, 1); row.Children.Add(value);
                    section.Children.Add(new Border { BorderBrush = (Avalonia.Media.IBrush?)Application.Current?.Resources["AppBorderBrush"], BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 8), Child = row });
                }
                content.Children.Add(section);
            }
            var raw = new Expander { Header = LocalizationService.Get("setup.advanced.raw"), Content = new TextBlock { Text = JsonDocument.Parse(item.RawJson).RootElement.ToString(), FontFamily = "Consolas", FontSize = 11, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(6, 8) } };
            content.Children.Add(raw);
        }
        SetDialogContent(dialog, content);
        await dialog.ShowDialog(this);
    }
    sealed record SetupParameter(string CategoryKey, string Label, string Value);
    static IReadOnlyList<SetupParameter> ReadSetupParameters(SetupEntry item)
    {
        using var doc = JsonDocument.Parse(item.RawJson);
        if (!doc.RootElement.TryGetProperty("Properties", out var props) || props.ValueKind != JsonValueKind.Object) return [];
        return props.EnumerateObject().Select(property =>
        {
            var key = property.Name;
            var category = key.StartsWith("Gearbox.", StringComparison.Ordinal) ? "setup.category.transmission"
                : key.StartsWith("Brakes.", StringComparison.Ordinal) ? "setup.category.braking"
                : key.StartsWith("Differentials.", StringComparison.Ordinal) ? "setup.category.differentials"
                : key.StartsWith("Suspensions.", StringComparison.Ordinal) ? "setup.category.suspension"
                : key.StartsWith("Axles.", StringComparison.Ordinal) ? "setup.category.bars"
                : key.StartsWith("Dampers.", StringComparison.Ordinal) ? "setup.category.dampers"
                : key.StartsWith("Wheels.Steering.", StringComparison.Ordinal) ? "setup.category.steering"
                : key.StartsWith("Wheels.", StringComparison.Ordinal) ? "setup.category.wheels"
                : "setup.category.electronics";
            var label = FriendlyParameterLabel(key);
            var rawValue = property.Value.ToString();
            var display = FormatParameterValue(rawValue);
            return new SetupParameter(category, label, display);
        }).OrderBy(x => Array.IndexOf(CategoryOrder, x.CategoryKey)).ThenBy(x => x.Label, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
    static readonly string[] CategoryOrder = ["setup.category.transmission", "setup.category.braking", "setup.category.differentials", "setup.category.suspension", "setup.category.bars", "setup.category.dampers", "setup.category.wheels", "setup.category.steering", "setup.category.electronics"];
    static string SplitIdentifier(string value) => System.Text.RegularExpressions.Regex.Replace(value, "(?<=[a-z0-9])(?=[A-Z])", " ");
    static string FriendlyParameterLabel(string key)
    {
        var parts = key.Split('.'); var nameKey = "setup.param." + parts[^1];
        var label = LocalizationService.Get(nameKey);
        if (label == nameKey) label = SplitIdentifier(parts[^1]);
        var corner = parts.FirstOrDefault(x => x is "FrontLeft" or "FrontRight" or "RearLeft" or "RearRight");
        return corner is null ? label : LocalizationService.Get("setup.corner." + corner) + " · " + label;
    }
    static string FormatParameterValue(string raw) => double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number.ToString("0.######", LocalizationService.Culture) : raw;
    void ExportSetup(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SetupEntry item }) return;
        if (item.Origin == SetupOrigin.AcrPersonal) { DropStatus.Text = LocalizationService.Get("setup.export.binary"); return; }
        try
        {
        using var entry = JsonDocument.Parse(item.RawJson);
        var root = new { ExportVersion = "1.0", ExportedBy = "CM-ACR", ExportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SourceGame = "AC Rally", Setups = new[] { entry.RootElement.Clone() } };
            var target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{item.CarName}_{item.Name}.json");
            File.WriteAllText(target, JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true }));
            DropStatus.Text = LocalizationService.Get("setup.export.done", target);
        }
        catch (Exception ex) { DropStatus.Text = LocalizationService.Get("setup.export.failed", ex.Message); }
    }
    void ToggleSetupFavorite(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SetupEntry item }) { item.IsFavorite = !item.IsFavorite; SaveCatalog(); ApplySetupView(); }
    }
    async void DeleteSetupFromLibrary(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SetupEntry item }) return;
        if (item.Origin != SetupOrigin.CmLibrary) return;
        var dialog = CreateDialog(LocalizationService.Get("setup.delete.title"), 500);
        var confirmed = false; var yes = new Button { Content = LocalizationService.Get("setup.delete.button"), Classes = { "danger" } }; var no = new Button { Content = LocalizationService.Get("common.cancel") };
        yes.Click += (_, _) => { confirmed = true; dialog.Close(); }; no.Click += (_, _) => dialog.Close();
        SetDialogContent(dialog, new StackPanel { Spacing = 14, Children = { new TextBlock { Text = item.Summary, FontSize = 17, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new TextBlock { Text = LocalizationService.Get("setup.delete.confirm", item.Summary), TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { no, yes } } } });
        await dialog.ShowDialog(this); if (!confirmed) return;
        var local = item.LocalJsonPath; entries.Remove(item);
        if (!string.IsNullOrWhiteSpace(local) && !entries.Any(x => x.LocalJsonPath.Equals(local, StringComparison.OrdinalIgnoreCase)) && File.Exists(local)) File.Delete(local);
        SaveCatalog(); ApplySearch(); RefreshVehicleView();
    }
    async void CompareSetup(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SetupEntry first }) return;
        if (!HasComparableParameters(first)) { DropStatus.Text = LocalizationService.Get("setup.compare.binary"); return; }
        var others = entries.Concat(acrPersonalSetups).Where(x => x != first && x.CarName.Equals(first.CarName, StringComparison.OrdinalIgnoreCase) && HasComparableParameters(x)).ToArray();
        if (others.Length == 0) { DropStatus.Text = LocalizationService.Get("setup.compare.need"); return; }
        // Use explicit user-facing strings so a SetupEntry object can never fall back to its technical type name.
        var chooser = new ComboBox { ItemsSource = others.Select(SetupCompareLabel).ToArray(), SelectedIndex = 0, MinWidth = 350 };
        var pick = CreateDialog(LocalizationService.Get("setup.compare.title"), 500);
        var accepted = false; var ok = new Button { Content = LocalizationService.Get("common.compare"), Classes = { "accent" } }; var cancel = new Button { Content = LocalizationService.Get("common.cancel") };
        ok.Click += (_, _) => { accepted = true; pick.Close(); }; cancel.Click += (_, _) => pick.Close();
        SetDialogContent(pick, new StackPanel { Spacing = 12, Children = { new TextBlock { Text = LocalizationService.Get("setup.compare.reference") }, chooser, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { cancel, ok } } } });
        await pick.ShowDialog(this); if (!accepted || chooser.SelectedIndex < 0 || chooser.SelectedIndex >= others.Length) return;
        var second = others[chooser.SelectedIndex];
        var dialog = CreateDialog(LocalizationService.Get("setup.compare.result.title"), 760);
        SetDialogContent(dialog, new TextBlock { FontSize = 12, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Text = $"{SetupCompareLabel(first)}\n↔\n{SetupCompareLabel(second)}\n\n{CompareParameters(first, second)}" });
        await dialog.ShowDialog(this);
    }
    static string SetupCompareLabel(SetupEntry item)
    {
        var details = $"{item.FriendlyCarName} · {item.StageLabel} · {item.SurfaceLabel}";
        if (!string.IsNullOrWhiteSpace(item.GameVersion)) details += " · " + item.GameVersion;
        return item.NameLabel + "\n" + details;
    }
    static bool HasComparableParameters(SetupEntry item)
    {
        if (item.Origin != SetupOrigin.CmLibrary) return false;
        try
        {
            using var doc = JsonDocument.Parse(item.RawJson);
            return doc.RootElement.TryGetProperty("Properties", out var properties) && properties.ValueKind == JsonValueKind.Object && properties.EnumerateObject().Any();
        }
        catch { return false; }
    }
    static string CompareParameters(SetupEntry a, SetupEntry b)
    {
        if (!HasComparableParameters(a) || !HasComparableParameters(b)) return LocalizationService.Get("setup.compare.binary");
        using var da = JsonDocument.Parse(a.RawJson); using var db = JsonDocument.Parse(b.RawJson);
        var pa = da.RootElement.GetProperty("Properties"); var pb = db.RootElement.GetProperty("Properties");
        if (pa.EnumerateObject().Count() == 0 || pb.EnumerateObject().Count() == 0) return LocalizationService.Get("setup.compare.binary");
        var names = pa.EnumerateObject().Select(x => x.Name).Union(pb.EnumerateObject().Select(x => x.Name)).OrderBy(x => x);
        return string.Join("\n", names.Select(n => { var av = pa.TryGetProperty(n, out var ax) ? FormatParameterValue(ax.ToString()) : "—"; var bv = pb.TryGetProperty(n, out var bx) ? FormatParameterValue(bx.ToString()) : "—"; var label = FriendlyParameterLabel(n); return av == bv ? $"=  {label}: {av}" : $"≠  {label}: {av}  →  {bv}"; }));
    }
    void UpdateGameStatus() => GameStatus.Text = LocalizationService.Get(game.InstallPath is null ? "game.notfound" : "game.detected") + (game.Cars.Count > 0 ? "\n" + LocalizationService.Get("game.cars", game.Cars.Count) : "") + (game.SaveExists ? "\n" + LocalizationService.Get("game.savefound") : "");
    void Show(string target, string title, string subtitle)
    {
        // HomeContent is the shared page host. Keep it visible and switch only its two child views.
        if (target != page && (target is "garage" or "liveries")) selectedVehicleId = null;
        page = target;
        BackLabel.Text = LocalizationService.Get("navigation.back");
        var vehiclePage = target is "liveries" or "garage";
        var showingVehicle = vehiclePage && selectedVehicleId is not null;
        if (VehicleFilter.Items.Count > 2 && VehicleFilter.Items[2] is ComboBoxItem setupFilter) setupFilter.IsVisible = target == "garage";
        if (target == "liveries" && VehicleFilter.SelectedIndex == 2) VehicleFilter.SelectedIndex = 0;
        HomeContent.IsVisible = true; LandingContent.IsVisible = target == "home"; DetailPanel.IsVisible = target != "home"; DropZone.IsVisible = target == "home"; StagePanel.IsVisible = target == "rallies"; SetupControls.IsVisible = target == "setups"; Items.IsVisible = target == "setups"; VehicleItems.IsVisible = vehiclePage && !showingVehicle; VehicleDetailPanel.IsVisible = target == "garage" && showingVehicle; LiveryCollectionPanel.IsVisible = target == "liveries" && showingVehicle; EmptyState.IsVisible = (target is "setups" or "liveries" or "garage") && !showingVehicle; SearchPanel.IsVisible = target != "home" && (!showingVehicle || target == "liveries"); VehicleFilter.IsVisible = vehiclePage && !showingVehicle; LiveryFilter.IsVisible = target == "liveries" && showingVehicle; LiverySort.IsVisible = LiveryFilter.IsVisible; ImportAction.IsVisible = target is "rallies" or "setups" or "liveries"; ImportAction.Content = target == "liveries" ? "＋  " + LocalizationService.Get("livery.import") : ImportAction.Content; ModuleFolderActions.IsVisible = target is "rallies" or "liveries" or "setups"; GameFolderButton.IsVisible = target is "rallies" or "liveries" or "setups"; LibraryFolderButton.IsVisible = GameFolderButton.IsVisible; SetupSourceNotice.IsVisible = target == "setups";
        HomeNav.Classes.Set("active", target == "home"); RallyNav.Classes.Set("active", target == "rallies"); LiveryNav.Classes.Set("active", target == "liveries"); SetupNav.Classes.Set("active", target == "setups"); GarageNav.Classes.Set("active", target == "garage");
        if (target == "home") { Greeting.Text = LocalizationService.Get("home.ready"); return; }
        var titleKey = target switch { "rallies" => "module.rallies.title", "liveries" => "module.liveries.title", "setups" => "module.setups.title", _ => "module.garage.title" };
        var subtitleKey = target switch { "rallies" => "module.rallies.sub", "liveries" => "module.liveries.sub", "setups" => "module.setups.sub", _ => "module.garage.sub" };
        DetailTitle.Text = LocalizationService.Get(titleKey); DetailSubtitle.Text = LocalizationService.Get(subtitleKey); EmptyState.Text = "";
        if (target == "rallies") { ImportAction.Content = "＋  " + LocalizationService.Get("stage.import.action"); Search.PlaceholderText = LocalizationService.Get("search.rally"); RefreshStageView(); EmptyState.Text = ""; }
        else if (target == "setups") { ImportAction.Content = "＋  " + LocalizationService.Get("setup.import.action"); Search.PlaceholderText = LocalizationService.Get("search.setup"); SetupSourceNotice.Text = LocalizationService.Get("setup.origin.summary", acrPersonalSetups.Count); ApplySetupView(); EmptyState.Text = LocalizationService.Get("empty.setup"); }
        else if (target == "liveries") { Items.ItemsSource = null; Search.PlaceholderText = selectedVehicleId is null ? LocalizationService.Get("search.vehicle") : LocalizationService.Get("search.livery"); RefreshVehicleView(); EmptyState.Text = game.Cars.Count == 0 ? LocalizationService.Get("empty.liveries") : LocalizationService.Get("game.cars", game.Cars.Count); if (selectedVehicleId is not null) RefreshLiveryCollection(); }
        else if (target == "garage") { Items.ItemsSource = null; Search.PlaceholderText = LocalizationService.Get("search.vehicle"); RefreshVehicleView(); EmptyState.Text = game.Cars.Count == 0 ? LocalizationService.Get("empty.cars") : LocalizationService.Get("game.cars", game.Cars.Count); UpdateSelectedVehicleCard(); }
        else { Items.ItemsSource = null; EmptyState.Text = LocalizationService.Get("empty.cars"); }
    }
    NavigationState CaptureNavigationState() => new(page, selectedVehicleId, Search.Text ?? "", MainScroll.Offset.Y, VehicleFilter.SelectedIndex, LiveryFilter.SelectedIndex, LiverySort.SelectedIndex, StageFilter.SelectedIndex, StageSort.SelectedIndex, SetupFilter.SelectedIndex, SetupSort.SelectedIndex);
    void NavigateTo(string target, string? vehicleId = null, string? search = null)
    {
        navigationHistory.Push(CaptureNavigationState()); selectedVehicleId = vehicleId; page = target;
        Search.Text = search ?? "";
        Show(target, "", ""); MainScroll.Offset = new Point(MainScroll.Offset.X, 0);
    }
    void RestoreNavigationState(NavigationState state)
    {
        page = state.Page; selectedVehicleId = state.VehicleId;
        VehicleFilter.SelectedIndex = state.VehicleFilter; LiveryFilter.SelectedIndex = state.LiveryFilter; LiverySort.SelectedIndex = state.LiverySort;
        StageFilter.SelectedIndex = state.StageFilter; StageSort.SelectedIndex = state.StageSort; SetupFilter.SelectedIndex = state.SetupFilter; SetupSort.SelectedIndex = state.SetupSort;
        Search.Text = state.Search; Show(state.Page, "", ""); MainScroll.Offset = new Point(MainScroll.Offset.X, state.ScrollY);
    }
    void GoBack(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (navigationHistory.Count > 0) RestoreNavigationState(navigationHistory.Pop());
        else if (page == "garage" && selectedVehicleId is not null) { selectedVehicleId = null; Show("garage", "", ""); }
        else Show("home", "", "");
    }
    void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Left && e.KeyModifiers.HasFlag(KeyModifiers.Alt) && DetailPanel.IsVisible) { GoBack(this, new Avalonia.Interactivity.RoutedEventArgs()); e.Handled = true; }
    }
    void ShowHome(object? s, Avalonia.Interactivity.RoutedEventArgs e) => NavigateTo("home");
    void ShowRallies(object? s, Avalonia.Interactivity.RoutedEventArgs e) => NavigateTo("rallies");
    void ShowLiveries(object? s, Avalonia.Interactivity.RoutedEventArgs e) => NavigateTo("liveries");
    void ShowSetups(object? s, Avalonia.Interactivity.RoutedEventArgs e) => NavigateTo("setups");
    void ShowGarage(object? s, Avalonia.Interactivity.RoutedEventArgs e) => NavigateTo("garage");
    void OpenVehicleDetail(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control || e.GetCurrentPoint(control).Properties.IsRightButtonPressed) return;
        if (control.DataContext is not VehicleTile tile) return;
        NavigateTo(page, tile.Id, "");
        if (page == "garage") UpdateSelectedVehicleCard();
        e.Handled = true;
    }
    void UpdateSelectedVehicleCard()
    {
        if (selectedVehicleId is null) return;
        var display = DisplayCarName(selectedVehicleId);
        var liveryRoot = Path.Combine(game.UserDataPath, "Liveries", selectedVehicleId);
        var installed = Directory.Exists(liveryRoot) ? Directory.GetDirectories(liveryRoot).Count(d => !Path.GetFileName(d).StartsWith('_') && !Path.GetFileName(d).StartsWith(".cmacr-", StringComparison.OrdinalIgnoreCase)) : 0;
        var setups = entries.Concat(acrPersonalSetups).Count(x => string.Equals(x.CarName, selectedVehicleId, StringComparison.OrdinalIgnoreCase) || string.Equals(x.FriendlyCarName, display, StringComparison.OrdinalIgnoreCase));
        VehicleDetailTitle.Text = display;
        VehicleDetailCounts.Text = LocalizationService.Get("vehicle.counts", installed, setups);
        VehicleDetailImage.Source = VehicleImage(selectedVehicleId);
    }
    LiveryCard? GetLiveryCard(object? sender)
    {
        if (sender is Control { DataContext: LiveryCard card }) return card;
        if (sender is MenuItem { Tag: string id }) return currentLiveryCards.FirstOrDefault(x => x.Package.Id == id);
        return null;
    }
    void SetLiveryStatus(string message) { LiveryStatus.Text = message; LiveryStatus.IsVisible = !string.IsNullOrWhiteSpace(message); DropStatus.Text = message; }
    static string TranslateLiveryError(Exception error)
    {
        var message = error.Message;
        if (message.Contains("cannot be identified exactly", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.vehicle");
        if (message.Contains("identifies", StringComparison.OrdinalIgnoreCase) || message.Contains("selected vehicle", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.incompatible");
        if (message.Contains("livery.json", StringComparison.OrdinalIgnoreCase) || message.Contains("incomplete", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.incomplete");
        if (message.Contains("unsafe path", StringComparison.OrdinalIgnoreCase) || message.Contains("links or junctions", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.unsafe");
        if (message.Contains("already uses the name", StringComparison.OrdinalIgnoreCase) || message.Contains("already occupies", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.conflict");
        if (message.Contains("changed outside CM-ACR", StringComparison.OrdinalIgnoreCase) || message.Contains("changed during", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.modified");
        if (message.Contains("Close Assetto Corsa Rally", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.closegame");
        if (message.Contains("library copy is missing", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.librarymissing");
        if (message.Contains("safe import limits", StringComparison.OrdinalIgnoreCase) || message.Contains("size", StringComparison.OrdinalIgnoreCase) || message.Contains("file-count", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.limit");
        if (message.Contains("Unsupported livery source", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.format");
        if (message.Contains("DDS", StringComparison.OrdinalIgnoreCase)) return LocalizationService.Get("livery.error.texture");
        return LocalizationService.Get("livery.error.generic");
    }
    async void InstallLivery(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (GetLiveryCard(sender) is not { } card || !card.CanInstall) return;
        if (!await ConfirmLiveryActionAsync(card.Package, LocalizationService.Get("livery.install.title"), LocalizationService.Get("livery.install.action"), LocalizationService.Get("livery.install.body", card.VehicleName, Path.Combine(game.UserDataPath, "Liveries", card.Package.CarId)))) return;
        try { await LiveryLibraryService.InstallAsync(card.Package, Path.Combine(game.UserDataPath, "Liveries")); RefreshLiveryCollection(); RefreshVehicleView(); }
        catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
    }
    async void UninstallLivery(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (GetLiveryCard(sender) is not { } card || !card.CanUninstall) return;
        if (!await ConfirmLiveryActionAsync(card.Package, LocalizationService.Get("livery.uninstall.title"), LocalizationService.Get("livery.uninstall"), LocalizationService.Get("livery.uninstall.body", card.VehicleName))) return;
        try { LiveryLibraryService.Uninstall(card.Package, Path.Combine(game.UserDataPath, "Liveries")); RefreshLiveryCollection(); RefreshVehicleView(); }
        catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
    }
    async void ReinstallLivery(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (GetLiveryCard(sender) is not { } card || !card.CanUninstall) return;
        if (!await ConfirmLiveryActionAsync(card.Package, LocalizationService.Get("livery.reinstall.title"), LocalizationService.Get("livery.reinstall"), LocalizationService.Get("livery.reinstall.body", card.VehicleName))) return;
        try { await LiveryLibraryService.ReinstallAsync(card.Package, Path.Combine(game.UserDataPath, "Liveries")); RefreshLiveryCollection(); RefreshVehicleView(); }
        catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
    }
    void ToggleLiveryFavorite(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (GetLiveryCard(sender) is { } card) { LiveryLibraryService.ToggleFavorite(card.Package); RefreshLiveryCollection(); } }
    void OpenLiveryFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (GetLiveryCard(sender) is { } card) OpenFolder(card.Package.IsManaged ? card.Package.LibraryPath : card.Package.InstalledPath, create: false); }
    async void ExportLivery(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (GetLiveryCard(sender) is not { } card) return;
        var source = card.Package.IsManaged ? card.Package.LibraryPath : card.Package.InstalledPath;
        if (string.IsNullOrWhiteSpace(source) || !Directory.Exists(source)) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = LocalizationService.Get("livery.export.title"), SuggestedFileName = card.Package.Name + ".zip", FileTypeChoices = [new FilePickerFileType("ZIP") { Patterns = ["*.zip"] }] });
        var path = file?.TryGetLocalPath(); if (path is null) return;
        var temp = path + ".cmacr-export-" + Guid.NewGuid().ToString("N") + ".tmp";
        try { ZipFile.CreateFromDirectory(source, temp, CompressionLevel.Optimal, includeBaseDirectory: false); File.Move(temp, path, true); SetLiveryStatus(LocalizationService.Get("livery.export.success", Path.GetFileName(path))); }
        catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
        finally { if (File.Exists(temp)) try { File.Delete(temp); } catch { } }
    }
    async void DeleteLivery(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (GetLiveryCard(sender) is not { } card || !card.Package.IsManaged) return;
        if (!await ConfirmLiveryActionAsync(card.Package, LocalizationService.Get("livery.delete.title"), LocalizationService.Get("livery.delete"), LocalizationService.Get("livery.delete.body", card.Package.Name))) return;
        try { LiveryLibraryService.DeleteFromLibrary(card.Package, Path.Combine(game.UserDataPath, "Liveries")); RefreshLiveryCollection(); RefreshVehicleView(); }
        catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
    }
    async Task<bool> ConfirmLiveryActionAsync(LiveryPackage package, string title, string action, string details)
    {
        var dialog = CreateDialog(title, 540); var accepted = false;
        var yes = new Button { Content = action, Classes = { "accent" }, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        var no = new Button { Content = LocalizationService.Get("common.cancel"), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) };
        yes.Click += (_, _) => { accepted = true; dialog.Close(); }; no.Click += (_, _) => dialog.Close();
        SetDialogContent(dialog, new StackPanel { Spacing = 14, Children = { new TextBlock { Text = package.Name, FontSize = 19, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new Border { Classes = { "card" }, Padding = new Thickness(13), Child = new TextBlock { Text = details, TextWrapping = Avalonia.Media.TextWrapping.Wrap } }, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { no, yes } } } });
        await dialog.ShowDialog(this); return accepted;
    }
    void SetVehicleTarget(string id, string target)
    {
        if (!vehicleNames.ContainsKey(id) && !game.Cars.Contains(id, StringComparer.OrdinalIgnoreCase)) return;
        NavigateTo(target, id);
    }
    void OpenSelectedVehicleLiveries(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (selectedVehicleId is { } id) SetVehicleTarget(id, "liveries"); }
    void OpenSelectedVehicleSetups(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { var id = selectedVehicleId; NavigateTo("setups", id, id is null ? "" : DisplayCarName(id)); }
    void OpenSelectedVehicleFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (selectedVehicleId is { } id) OpenFolder(Path.Combine(game.UserDataPath, "Liveries", id), create: true); }
    void OpenVehicleLiveriesFromMenu(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (sender is MenuItem { Tag: string id }) SetVehicleTarget(id, "liveries"); }
    void OpenVehicleSetupsFromMenu(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (sender is MenuItem { Tag: string id }) NavigateTo("setups", id, DisplayCarName(id)); }
    void OpenVehicleFolderFromMenu(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (sender is MenuItem { Tag: string id }) OpenFolder(Path.Combine(game.UserDataPath, "Liveries", id), create: true); }
    async void ImportVehicleLiveryFromMenu(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { if (sender is MenuItem { Tag: string id }) await PickLiveryFiles(id); }
    async void ImportSelectedVehicleLivery(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    { await PickLiveryFiles(selectedVehicleId); }
    async Task PickLiveryFiles(string? vehicleId)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = LocalizationService.Get("livery.picker"), AllowMultiple = true, FileTypeFilter = [new(LocalizationService.Get("livery.compatible")) { Patterns = ["*.zip", "*.rar", "*.7z", "*"] }] });
        await ImportLiveryPaths(files.Select(f => f.TryGetLocalPath()).Where(p => p is not null).Cast<string>(), vehicleId);
    }
    async Task ImportLiveryPaths(IEnumerable<string> paths, string? vehicleId)
    {
        var candidates = paths.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray(); if (candidates.Length == 0) return;
        try
        {
            var known = vehicleNames.Keys.Concat(game.Cars).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var imported = await LiveryLibraryService.ImportAsync(candidates, vehicleId, known, Path.Combine(game.UserDataPath, "Liveries"));
            SetLiveryStatus(LocalizationService.Get("livery.import.success", imported.Count));
            foreach (var package in imported)
            {
                if (!await ConfirmLiveryInstallAsync(package)) continue;
                try { await LiveryLibraryService.InstallAsync(package, Path.Combine(game.UserDataPath, "Liveries")); }
                catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
            }
            RefreshVehicleView(); UpdateSelectedVehicleCard();
        }
        catch (InvalidDataException ex) when (vehicleId is null && ex.Message.Contains("cannot be identified exactly", StringComparison.OrdinalIgnoreCase))
        {
            var selected = await ChooseLiveryVehicleAsync(); if (selected is not null) await ImportLiveryPaths(candidates, selected);
        }
        catch (Exception ex) { SetLiveryStatus(LocalizationService.Get("livery.import.failed", TranslateLiveryError(ex))); }
    }
    async Task<string?> ChooseLiveryVehicleAsync()
    {
        var dialog = CreateDialog(LocalizationService.Get("livery.vehicle.choose.title"), 650); string? selected = null;
        var cards = new WrapPanel { ItemWidth = 160 };
        foreach (var id in vehicleNames.Keys.Concat(game.Cars).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(id => DisplayCarName(id), StringComparer.CurrentCultureIgnoreCase))
        {
            var stack = new StackPanel { Spacing = 5, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
            if (VehicleImage(id) is { } image) stack.Children.Add(new Image { Source = image, Width = 125, Height = 75, Stretch = Avalonia.Media.Stretch.UniformToFill });
            else stack.Children.Add(new TextBlock { Text = "◇", FontSize = 34, Height = 75, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Foreground = (Avalonia.Media.IBrush?)Application.Current?.Resources["AppMutedBrush"] });
            stack.Children.Add(new TextBlock { Text = DisplayCarName(id), TextWrapping = Avalonia.Media.TextWrapping.Wrap, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center });
            var button = new Button { Content = stack, Width = 150, Height = 115, Margin = new Thickness(4), Tag = id };
            button.Click += (_, _) => { selected = (string)button.Tag!; dialog.Close(); }; cards.Children.Add(button);
        }
        SetDialogContent(dialog, new StackPanel { Spacing = 10, Children = { new TextBlock { Text = LocalizationService.Get("livery.vehicle.choose.help"), TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new ScrollViewer { Height = 560, Content = cards } } });
        await dialog.ShowDialog(this); return selected;
    }
    async Task<bool> ConfirmLiveryInstallAsync(LiveryPackage package)
    {
        var dialog = CreateDialog(LocalizationService.Get("livery.install.title"), 520); var accepted = false;
        var install = new Button { Content = LocalizationService.Get("livery.install.action"), Classes = { "accent" }, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        var cancel = new Button { Content = LocalizationService.Get("common.cancel"), Margin = new Thickness(0, 0, 8, 0) };
        install.Click += (_, _) => { accepted = true; dialog.Close(); }; cancel.Click += (_, _) => dialog.Close();
        SetDialogContent(dialog, new StackPanel { Spacing = 14, Children = { new TextBlock { Text = package.Name, FontSize = 19, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new TextBlock { Text = LocalizationService.Get("livery.install.body", DisplayCarName(package.CarId), Path.Combine(game.UserDataPath, "Liveries", package.CarId)), TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { cancel, install } } } });
        await dialog.ShowDialog(this); return accepted;
    }
    void VehicleDragOver(object? sender, DragEventArgs e)
    { e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; }
    async void VehicleDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is not null) await ImportLiveryPaths(files.Select(f => f.TryGetLocalPath()).Where(p => p is not null).Cast<string>(), selectedVehicleId);
        e.Handled = true;
    }
    async void ChooseGame(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var folder = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = LocalizationService.Get("game.picker"), AllowMultiple = false });
        if (folder.Count == 0) return; game = GameDiscovery.Scan(folder[0].TryGetLocalPath()); UpdateGameStatus(); UpdateStageDestination(); RefreshVehicleView();
    }
    async void ImportFiles(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (page == "liveries") { await PickLiveryFiles(selectedVehicleId); return; }
        IReadOnlyList<FilePickerFileType>? filters = page == "rallies"
            ? [
                new FilePickerFileType(LocalizationService.Get("stage.filter.all")) { Patterns = ["*.zip", "*.rar", "*.7z"] },
                new FilePickerFileType(LocalizationService.Get("stage.filter.zip")) { Patterns = ["*.zip"] },
                new FilePickerFileType(LocalizationService.Get("stage.filter.rar")) { Patterns = ["*.rar"] },
                new FilePickerFileType(LocalizationService.Get("stage.filter.7z")) { Patterns = ["*.7z"] }
              ]
            : [new FilePickerFileType(LocalizationService.Get("files.compatible")) { Patterns = ["*"] }];
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = page == "rallies" ? LocalizationService.Get("stage.picker") : LocalizationService.Get("files.picker"), AllowMultiple = true, FileTypeFilter = filters });
        await ImportPaths(files.Select(f => f.TryGetLocalPath()).Where(p => p is not null).Cast<string>());
    }
    async void ImportStageFolder(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = LocalizationService.Get("stage.import.folder"), AllowMultiple = true });
        await ImportPaths(folders.Select(f => f.TryGetLocalPath()).Where(p => p is not null).Cast<string>());
    }
    async void OnDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is null) return;
        await ImportPaths(files.Select(f => f.TryGetLocalPath()).Where(p => p is not null).Cast<string>()); e.Handled = true;
    }
    async Task ImportPaths(IEnumerable<string> paths)
    {
        if (page == "liveries" || page == "garage" && selectedVehicleId is not null)
        { await ImportLiveryPaths(paths, selectedVehicleId); return; }
        var added = 0; var catalogChanged = false; var stageIdentified = false; var messages = new List<string>();
        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                if (page == "rallies")
                {
                    var snapshot = Path.Combine(Path.GetTempPath(), "CM-ACR", "Stage-import", Guid.NewGuid().ToString("N") + ".zip");
                    try
                    {
                        var package = await Task.Run(() => StageArchiveAnalyzer.AnalyzeFolder(path, snapshot));
                        var existing = stagePackages.FirstOrDefault(x => x.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase));
                        var conflict = FindStageConflict(package);
                        package.CatalogWarning = conflict;
                        await StageLibraryService.StoreAsync(package, existing);
                        if (existing is not null) stagePackages.Remove(existing); else added++;
                        await StageLibraryService.RefreshStateAsync(package, game.ModsPath);
                        stagePackages.Insert(0, package); catalogChanged = true; stageIdentified = true;
                        messages.Add(LocalizationService.Get("import.stage", package.Name, package.Files.Count));
                    }
                    catch (Exception ex) { messages.Add(LocalizationService.Get("import.archive.error", Path.GetFileName(path), ex.Message)); }
                    finally { try { if (File.Exists(snapshot)) File.Delete(snapshot); } catch { } }
                    continue;
                }
                foreach (var file in Directory.EnumerateFiles(path, "*.json", SearchOption.AllDirectories).Take(100))
                    try { var before = entries.Count; ImportSetupJson(file); added += entries.Count - before; } catch { }
                messages.Add(LocalizationService.Get("import.folder", Path.GetFileName(path))); continue;
            }
            var ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".json")
            {
                try { var before = entries.Count; ImportSetupJson(path); added += entries.Count - before; catalogChanged = true; messages.Add(LocalizationService.Get("import.setup", Path.GetFileName(path))); }
                catch (Exception ex) { messages.Add(LocalizationService.Get("import.json.error", Path.GetFileName(path), ex.Message)); }
            }
            else if (ext is ".zip" or ".rar" or ".7z")
            {
                try
                {
                    var package = await Task.Run(() => StageArchiveAnalyzer.Analyze(path));
                    var existing = stagePackages.FirstOrDefault(x => x.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase));
                    package.CatalogWarning = FindStageConflict(package);
                    await StageLibraryService.StoreAsync(package, existing);
                    if (existing is not null) stagePackages.Remove(existing); else added++;
                    await StageLibraryService.RefreshStateAsync(package, game.ModsPath);
                    stagePackages.Insert(0, package);
                    catalogChanged = true;
                    messages.Add(LocalizationService.Get("import.stage", package.Name, package.Files.Count)); stageIdentified = true;
                }
                catch (Exception ex) { messages.Add(LocalizationService.Get("import.archive.error", Path.GetFileName(path), ex.Message)); }
            }
            else messages.Add(LocalizationService.Get("import.format.unknown", Path.GetFileName(path)));
        }
        if (catalogChanged) { SaveCatalog(); SaveStageCatalog(); }
        if (stageIdentified) Show("rallies", "", "");
        DropStatus.Text = string.Join("\n", messages); StageStatus.Text = string.Join("\n", messages);
        RefreshStageView();
        if (page == "setups") ApplySetupView();
        await Task.CompletedTask;
    }
    string? FindStageConflict(StagePackage package)
    {
        var conflicting = stagePackages.Where(x => !x.Id.Equals(package.Id, StringComparison.OrdinalIgnoreCase))
            .SelectMany(x => x.Files.Select(oldFile => new { Package = x, File = oldFile }))
            .FirstOrDefault(old => package.Files.Any(newFile => newFile.Name.Equals(old.File.Name, StringComparison.OrdinalIgnoreCase) && !newFile.Sha256.Equals(old.File.Sha256, StringComparison.OrdinalIgnoreCase)));
        return conflicting is null ? null : LocalizationService.Get("import.archive.conflict", conflicting.Package.Name, conflicting.File.Name);
    }
    void ApplySearch()
    {
        if (page == "setups") ApplySetupView();
        else if (page == "rallies") RefreshStageView();
        else if (page == "liveries" && selectedVehicleId is not null) RefreshLiveryCollection();
        else if (page is "liveries" or "garage") RefreshVehicleView();
    }
    void SearchChanged(object? s, Avalonia.Controls.TextChangedEventArgs e) => ApplySearch();
    void VehicleViewChanged(object? s, SelectionChangedEventArgs e) => RefreshVehicleView();
    void LiveryViewChanged(object? s, SelectionChangedEventArgs e) => RefreshLiveryCollection();
    void ClearSearch(object? s, Avalonia.Interactivity.RoutedEventArgs e) { Search.Text = ""; ApplySearch(); }
    void ApplyTheme()
    {
        var variant = themeIndex switch { 0 => ThemeVariant.Default, 1 => ThemeVariant.Light, _ => ThemeVariant.Dark };
        RequestedThemeVariant = variant;
        if (Application.Current is not { } app) return;
        app.RequestedThemeVariant = variant;
        var systemLight = themeIndex == 0 && app.ActualThemeVariant == ThemeVariant.Light;
        var palette = themeIndex == 1 || systemLight
            ? new[] { "#F1F2F2", "#F8F9F9", "#FFFFFF", "#CDD3D7", "#20252A", "#535E67", "#C9253C", "#FFFFFF" }
            : themeIndex == 2
                ? new[] { "#11151A", "#171B20", "#1B2026", "#30373F", "#F3F4F5", "#A9B2BC", "#E3263A", "#FFFFFF" }
                : new[] { "#1B1E22", "#22262B", "#292E34", "#3B4148", "#F1F3F5", "#B8C0C8", "#E3263A", "#FFFFFF" };
        var keys = new[] { "AppBackgroundBrush", "AppSidebarBrush", "AppCardBrush", "AppBorderBrush", "AppTextBrush", "AppMutedBrush", "AppAccentBrush", "AppAccentTextBrush" };
        for (var i = 0; i < keys.Length; i++) app.Resources[keys[i]] = Avalonia.Media.Brush.Parse(palette[i]);
        app.Resources["AppDangerBrush"] = Avalonia.Media.Brush.Parse(themeIndex == 1 || systemLight ? "#B42318" : themeIndex == 2 ? "#FF3448" : "#D9273F");
    }
    void SetTheme(int index)
    {
        themeIndex = Math.Clamp(index, 0, 2);
        ApplyTheme();
        SaveThemePreference();
    }
    async void ShowAppearance(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var dialog = CreateDialog(LocalizationService.Get("appearance.title"), 570);
        var choices = new WrapPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
        var names = new[] { LocalizationService.Get("appearance.system"), LocalizationService.Get("appearance.light"), LocalizationService.Get("appearance.sport") };
        var descriptions = new[] { LocalizationService.Get("appearance.system.desc"), LocalizationService.Get("appearance.light.desc"), LocalizationService.Get("appearance.sport.desc") };
        var surfaces = new[] { "#292E34", "#F1F2F2", "#1B2026" };
        var accents = new[] { "#E3263A", "#C9253C", "#FF3448" };
        for (var i = 0; i < names.Length; i++)
        {
            var selected = i == themeIndex;
            var swatch = new Border { Width = 150, Height = 155, Margin = new Thickness(7), Padding = new Thickness(12), CornerRadius = new Avalonia.CornerRadius(12), Background = Avalonia.Media.Brush.Parse(surfaces[i]), BorderBrush = Avalonia.Media.Brush.Parse(selected ? accents[i] : "#69727A"), BorderThickness = new Thickness(selected ? 2 : 1) };
            var preview = new StackPanel { Spacing = 9, Children =
            {
                new TextBlock { Text = LocalizationService.Get(selected ? "appearance.selected" : "appearance.choose"), FontSize = 12, Foreground = Avalonia.Media.Brush.Parse(selected ? accents[i] : "#A9B2BC") },
                new Border { Height = 42, CornerRadius = new Avalonia.CornerRadius(7), Background = Avalonia.Media.Brush.Parse(accents[i]), Child = new TextBlock { Text = "CM-ACR", Foreground = Avalonia.Media.Brushes.White, FontWeight = Avalonia.Media.FontWeight.Bold, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center } },
                new TextBlock { Text = names[i], FontWeight = Avalonia.Media.FontWeight.Bold, FontSize = 16, Foreground = Avalonia.Media.Brush.Parse(i == 1 ? "#20252A" : "#F3F4F5") },
                new TextBlock { Text = descriptions[i], FontSize = 11, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Foreground = Avalonia.Media.Brush.Parse(i == 1 ? "#37414A" : "#D1D7DD") }
            } };
            swatch.Child = preview;
            var button = new Button { Content = swatch, Padding = new Thickness(0), Background = Avalonia.Media.Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(3) };
            var choice = i;
            button.Click += (_, _) => { SetTheme(choice); dialog.Close(); };
            choices.Children.Add(button);
        }
        SetDialogContent(dialog, new StackPanel { Spacing = 14, Children = { new TextBlock { Text = LocalizationService.Get("appearance.heading"), FontSize = 20, FontWeight = Avalonia.Media.FontWeight.Bold, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, choices } });
        await dialog.ShowDialog(this);
    }
    async void About(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionText = LocalizationService.Get("about.version", $"{version?.Major ?? 0}.{version?.Minor ?? 0}.{version?.Build ?? 0}");
        var light = themeIndex == 1 || themeIndex == 0 && Application.Current?.ActualThemeVariant == ThemeVariant.Light;
        var foreground = Avalonia.Media.Brush.Parse(light ? "#20242A" : "#F1F3F5");
        var muted = Avalonia.Media.Brush.Parse(light ? "#515B65" : "#B8C0C8");
        var surface = Avalonia.Media.Brush.Parse(light ? "#FFFFFF" : "#20252B");
        var hero = new Image { Source = new Bitmap(AssetLoader.Open(new Uri("avares://CM-ACR/Assets/about-rally.png"))), Stretch = Avalonia.Media.Stretch.UniformToFill, Height = 220 };
        var linkPanel = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 8, RowSpacing = 8 };
        var aboutLinks = new (string Key, string Url, string Icon)[]
        {
            ("about.link.repository", "https://github.com/LeSireDeGrave/CM-ACR", "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 M8,18 C8,16 8,15 7,14 C5,14 4,13 4,11 C4,10 4,9 5,8 C5,7 5,6 5,5 C7,5 8,6 9,6 C11,5 13,5 15,6 C16,6 17,5 19,5 C19,6 19,7 19,8 C20,9 20,10 20,11 C20,13 19,14 17,14 C16,15 16,16 16,18"),
            ("about.link.issues", "https://github.com/LeSireDeGrave/CM-ACR/issues", "M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3 M12,7 L12,13 M12,17 L12,17"),
            ("about.link.releases", "https://github.com/LeSireDeGrave/CM-ACR/releases", "M20,13 L13,20 L4,11 L4,4 L11,4 Z M8,8 L8,8"),
            ("about.link.license", "https://opensource.org/license/mit", "M6,3 L14,3 L19,8 L19,21 L6,21 Z M14,3 L14,8 L19,8 M9,13 L16,13 M9,16 L16,16")
        };
        for (var i = 0; i < aboutLinks.Length; i++)
        {
            var link = aboutLinks[i];
            var linkButton = new Button
            {
                MinHeight = 42,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                Padding = new Thickness(10, 7),
                Content = new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Spacing = 9,
                    Children =
                    {
                        new PathIcon { Width = 17, Height = 17, Foreground = foreground, Data = Avalonia.Media.Geometry.Parse(link.Icon) },
                        new TextBlock { Text = LocalizationService.Get(link.Key), Foreground = foreground, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap }
                    }
                }
            };
            linkButton.Click += (_, _) => { try { Process.Start(new ProcessStartInfo(link.Url) { UseShellExecute = true }); } catch { } };
            Grid.SetColumn(linkButton, i % 2);
            Grid.SetRow(linkButton, i / 2);
            linkPanel.Children.Add(linkButton);
        }
        var content = new StackPanel { Margin = new Thickness(20), Spacing = 12, Children =
        {
            new StackPanel { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, Spacing = 8, Children =
            {
                new Border { Width = 58, Height = 58, CornerRadius = new Avalonia.CornerRadius(18), Background = Avalonia.Media.Brush.Parse("#D9273F"), Child = new TextBlock { Text = "⚑", FontSize = 32, Foreground = Avalonia.Media.Brushes.White, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center } },
                new TextBlock { Text = "CM-ACR", FontSize = 36, FontWeight = Avalonia.Media.FontWeight.Bold, Foreground = foreground, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new TextBlock { Text = LocalizationService.Get("about.product"), FontSize = 13, Foreground = foreground, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new Border { CornerRadius = new Avalonia.CornerRadius(18), BorderBrush = Avalonia.Media.Brush.Parse("#D9273F"), BorderThickness = new Thickness(1), Padding = new Thickness(12, 6), Child = new TextBlock { Text = versionText, Foreground = Avalonia.Media.Brush.Parse("#FF5B6E"), FontWeight = Avalonia.Media.FontWeight.SemiBold, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap } }
            } },
            new Border { CornerRadius = new Avalonia.CornerRadius(12), ClipToBounds = true, Child = hero },
            new TextBlock { Text = LocalizationService.Get("about.slogan"), FontSize = 14, FontStyle = Avalonia.Media.FontStyle.Italic, Foreground = foreground, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            new Border { Height = 1, Background = Avalonia.Media.Brush.Parse(light ? "#D8DDE2" : "#424950"), Margin = new Thickness(0, 3) },
            new TextBlock { Text = LocalizationService.Get("about.concept"), FontSize = 11, Foreground = foreground, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            new TextBlock { Text = "PILOTE X  ·  N° 68", FontSize = 18, FontWeight = Avalonia.Media.FontWeight.Bold, FontStyle = Avalonia.Media.FontStyle.Italic, Foreground = Avalonia.Media.Brush.Parse("#FF5B6E"), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            new TextBlock { Text = LocalizationService.Get("about.ai"), FontSize = 12, Foreground = muted, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            new TextBlock { Text = LocalizationService.Get("about.mit"), FontSize = 12, Foreground = foreground, FontWeight = Avalonia.Media.FontWeight.SemiBold, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            linkPanel,
            new Border { Height = 1, Background = Avalonia.Media.Brush.Parse(light ? "#D8DDE2" : "#424950"), Margin = new Thickness(0, 3) },
            new TextBlock { Text = "© 2026 Pilote X", FontSize = 12, Foreground = foreground, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            new TextBlock { Text = LocalizationService.Get("about.independent"), FontSize = 12, Foreground = muted, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, TextAlignment = Avalonia.Media.TextAlignment.Center, TextWrapping = Avalonia.Media.TextWrapping.Wrap }
        } };
        var d = new Window { Title = LocalizationService.Get("about.title"), Width = 620, Height = 760, MinWidth = 400, MinHeight = 500, MaxWidth = 900, MaxHeight = 1000, CanResize = true, Background = surface, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = content } };
        await d.ShowDialog(this);
    }
    void LaunchGame(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (game.InstallPath is null) { DropStatus.Text = "Assetto Corsa Rally n’a pas été détecté. Sélectionne son dossier dans la barre latérale."; return; }
        try { Process.Start(new ProcessStartInfo("steam://run/2493520") { UseShellExecute = true }); } catch (Exception ex) { DropStatus.Text = "Lancement Steam impossible : " + ex.Message; }
    }
    async Task<bool> ConfirmStageActionAsync(StagePackage package, string title, string action, string details)
    {
        var dialog = CreateDialog(title, 560);
        var accepted = false;
        var yes = new Button { Content = action, Classes = { "accent" }, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        var no = new Button { Content = LocalizationService.Get("common.cancel"), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) };
        yes.Click += (_, _) => { accepted = true; dialog.Close(); }; no.Click += (_, _) => dialog.Close();
        SetDialogContent(dialog, new StackPanel { Spacing = 14, Children = { new TextBlock { Text = package.Name, FontSize = 19, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new Border { Classes = { "card" }, Padding = new Thickness(13), Child = new TextBlock { Text = details, TextWrapping = Avalonia.Media.TextWrapping.Wrap } }, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { no, yes } } } });
        await dialog.ShowDialog(this); return accepted;
    }
    async Task RunStageActionAsync(StagePackage package, Func<Task<StageInstallResult>> action)
    {
        var previous = package.State;
        package.State = "Opération en cours…"; RefreshStageView();
        var result = await action();
        if (result.Success && previous == "Non installé") package.DateInstalled = DateTime.Now;
        if (game.ModsPath is not null) await StageLibraryService.RefreshStateAsync(package, game.ModsPath);
        if (result.Success && package.State == "Non installé" && previous == "Désactivé") package.State = "Non installé";
        StageStatus.Text = LocalizationService.TranslateStageMessage(result.Message); DropStatus.Text = StageStatus.Text; SaveStageCatalog(); RefreshStageView();
    }
    async void InstallStage(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package }) return;
        if (game.ModsPath is null) { package.State = "Dossier du jeu requis"; return; }
        if (!await ConfirmStageActionAsync(package, LocalizationService.Get("stage.confirm.install.title"), LocalizationService.Get("stage.confirm.install.action"), LocalizationService.Get("stage.confirm.install.body", game.ModsPath))) return;
        await RunStageActionAsync(package, () => StageInstallService.InstallAsync(package, game.ModsPath));
    }
    async void OpenStageActions(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package }) return;
        var dialog = CreateDialog(LocalizationService.Get("stage.manage.title"), 470);
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 9 };
        panel.Children.Add(new TextBlock { Text = package.Name, FontSize = 18, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        void Add(string label, EventHandler<Avalonia.Interactivity.RoutedEventArgs> action)
        {
            var button = new Button { Content = label, DataContext = package, HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left, Padding = new Thickness(14, 10) };
            button.Click += (_, args) => { dialog.Close(); action(button, args); };
            panel.Children.Add(button);
        }
        Add(LocalizationService.Get("stage.install.acr"), InstallStage);
        Add(LocalizationService.Get("stage.reinstall"), ReinstallStage);
        Add(LocalizationService.Get("common.activate"), ActivateStage);
        Add(LocalizationService.Get("common.deactivate"), DeactivateStage);
        Add(LocalizationService.Get("stage.uninstall"), UninstallStage);
        SetDialogContent(dialog, panel);
        await dialog.ShowDialog(this);
    }
    async void ReinstallStage(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package } || game.ModsPath is null) return;
        if (!await ConfirmStageActionAsync(package, LocalizationService.Get("stage.confirm.reinstall.title"), LocalizationService.Get("stage.reinstall"), LocalizationService.Get("stage.confirm.reinstall.body"))) return;
        await RunStageActionAsync(package, () => StageInstallService.ReinstallAsync(package, game.ModsPath));
    }
    async void ActivateStage(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package } || game.ModsPath is null) return;
        if (!await ConfirmStageActionAsync(package, LocalizationService.Get("stage.confirm.activate.title"), LocalizationService.Get("common.activate"), LocalizationService.Get("stage.confirm.activate.body"))) return;
        await RunStageActionAsync(package, () => StageInstallService.ActivateAsync(package, game.ModsPath));
    }
    async void DeactivateStage(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package } || game.ModsPath is null) return;
        if (!await ConfirmStageActionAsync(package, LocalizationService.Get("stage.confirm.disable.title"), LocalizationService.Get("common.deactivate"), LocalizationService.Get("stage.confirm.disable.body"))) return;
        await RunStageActionAsync(package, () => StageInstallService.DisableAsync(package, game.ModsPath));
    }
    async void UninstallStage(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package } || game.ModsPath is null) return;
        if (!await ConfirmStageActionAsync(package, LocalizationService.Get("stage.confirm.uninstall.title"), LocalizationService.Get("stage.uninstall"), LocalizationService.Get("stage.confirm.uninstall.body"))) return;
        await RunStageActionAsync(package, () => StageInstallService.UninstallAsync(package, game.ModsPath));
    }
    void OpenStageArchive(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: StagePackage package } && File.Exists(package.ArchivePath)) Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{package.ArchivePath}\"") { UseShellExecute = true });
    }
    void ToggleStageFavorite(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: StagePackage package }) { package.IsFavorite = !package.IsFavorite; SaveStageCatalog(); RefreshStageView(); }
    }
    void OpenStageLibraryFolder(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: StagePackage package })
        {
            var folder = Path.GetDirectoryName(package.ArchivePath);
            if (folder is not null && Directory.Exists(folder)) Process.Start(new ProcessStartInfo("explorer.exe", folder) { UseShellExecute = true });
        }
    }
    async void ChooseLibraryLocation(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var folder = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = LocalizationService.Get("library.picker"), AllowMultiple = false });
        if (folder.Count == 0) return;
        var path = folder[0].TryGetLocalPath(); if (path is null) return;
        try { await StageLibraryService.ChangeRootAsync(path, stagePackages, entries, LiveryLibraryService.Load()); SaveCatalog(); UpdateStageDestination(); RefreshVehicleView(); if (page == "liveries" && selectedVehicleId is not null) RefreshLiveryCollection(); }
        catch (Exception ex) { DropStatus.Text = "Déplacement de la bibliothèque interrompu : " + ex.Message; }
    }
    async void DeleteStageFromLibrary(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: StagePackage package }) return;
        var dialog = CreateDialog(LocalizationService.Get("stage.delete.title"), 540);
        var confirmed = false;
        var remove = new Button { Content = LocalizationService.Get("stage.delete.confirmbutton"), Classes = { "danger" }, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        var cancel = new Button { Content = LocalizationService.Get("common.cancel"), Margin = new Thickness(0, 0, 8, 0) };
        remove.Click += (_, _) => { confirmed = true; dialog.Close(); }; cancel.Click += (_, _) => dialog.Close();
        SetDialogContent(dialog, new StackPanel { Spacing = 14, Children = { new TextBlock { Text = package.Name, FontSize = 18, FontWeight = Avalonia.Media.FontWeight.Bold, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new TextBlock { Text = LocalizationService.Get("stage.delete.confirm.body"), TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { cancel, remove } } } });
        await dialog.ShowDialog(this); if (!confirmed) return;
        var library = Path.GetFullPath(StageLibraryService.Root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var archive = Path.GetFullPath(package.ArchivePath);
        if (archive.StartsWith(library, StringComparison.OrdinalIgnoreCase) && File.Exists(archive)) File.Delete(archive);
        var creditsRoot = Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "stage-credits"));
        var creditsPath = Path.GetFullPath(Path.Combine(creditsRoot, package.Id + ".md"));
        if (creditsPath.StartsWith(creditsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(creditsPath)) File.Delete(creditsPath);
        var packageFolder = Path.GetDirectoryName(archive);
        if (packageFolder is not null && packageFolder.StartsWith(library, StringComparison.OrdinalIgnoreCase))
            try { if (Directory.Exists(packageFolder) && !Directory.EnumerateFileSystemEntries(packageFolder).Any()) Directory.Delete(packageFolder); } catch { }
        stagePackages.Remove(package); SaveStageCatalog(); RefreshStageView();
    }
}
