using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Avalonia;

namespace CMACR;

public static class LocalizationService
{
    public sealed record Language(string Culture, string Code, string NativeName, string Flag);
    public static readonly Language[] Languages =
    [
        new("fr-FR", "FR", "Français", "🇫🇷"), new("en-GB", "GB", "English", "🇬🇧"),
        new("de-DE", "DE", "Deutsch", "🇩🇪"), new("da-DK", "DK", "Dansk", "🇩🇰"),
        new("it-IT", "IT", "Italiano", "🇮🇹"), new("es-ES", "ES", "Español", "🇪🇸"),
        new("zh-CN", "CN", "简体中文", "🇨🇳"), new("ja-JP", "JP", "日本語", "🇯🇵"),
        new("ko-KR", "KR", "한국어", "🇰🇷")
    ];
    static readonly Dictionary<string, Dictionary<string, string>> tables = LoadTables();
    static string active = "en-GB";
    public static string CultureName => active;
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(active);
    public static Language Current => Languages.First(x => x.Culture == active);
    public static event Action? Changed;

    static Dictionary<string, Dictionary<string, string>> LoadTables()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CMACR.Resources.Localization.json");
        return stream is null ? new() : JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream) ?? new();
    }
    public static string Get(string key, params object?[] args)
    {
        var value = tables.GetValueOrDefault(active)?.GetValueOrDefault(key)
            ?? tables.GetValueOrDefault("en-GB")?.GetValueOrDefault(key) ?? key;
        return args.Length == 0 ? value : string.Format(Culture, value, args);
    }
    public static string DetectFirstRunLanguage()
    {
        var windows = CultureInfo.CurrentUICulture.Name;
        var exact = Languages.FirstOrDefault(x => x.Culture.Equals(windows, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact.Culture;
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return Languages.FirstOrDefault(x => CultureInfo.GetCultureInfo(x.Culture).TwoLetterISOLanguageName == language)?.Culture ?? "en-GB";
    }
    public static void SetLanguage(string culture)
    {
        if (!Languages.Any(x => x.Culture == culture)) culture = "en-GB";
        active = culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        if (Application.Current is { } app)
            foreach (var pair in tables.GetValueOrDefault(active) ?? tables.GetValueOrDefault("en-GB") ?? new())
                app.Resources[$"Loc.{pair.Key}"] = pair.Value;
        Changed?.Invoke();
    }
    public static void Initialize(string? savedCulture)
    {
        SetLanguage(string.IsNullOrWhiteSpace(savedCulture) ? DetectFirstRunLanguage() : savedCulture);
    }
    public static string TranslateStageMessage(string message)
    {
        if (message.StartsWith("Ferme Assetto Corsa Rally", StringComparison.Ordinal)) return Get("stage.result.closegame");
        if (message.StartsWith("Spéciale installée et vérifiée", StringComparison.Ordinal)) return Get("stage.result.installed");
        if (message.StartsWith("Spéciale désactivée", StringComparison.Ordinal)) return Get("stage.result.disabled");
        if (message.StartsWith("Spéciale activée", StringComparison.Ordinal)) return Get("stage.result.activated");
        if (message.StartsWith("Spéciale désinstallée d’ACR", StringComparison.Ordinal)) return Get("stage.result.uninstalled");
        if (message.StartsWith("Cette spéciale est déjà installée", StringComparison.Ordinal)) return Get("stage.result.already");
        if (message.StartsWith("Espace disque insuffisant", StringComparison.Ordinal)) return Get("stage.result.disk");
        if (message.StartsWith("Le dossier ~mods détecté n’existe plus", StringComparison.Ordinal)) return Get("stage.result.destination");
        if (message.StartsWith("Un fichier cible existe déjà", StringComparison.Ordinal)) return Get("stage.result.conflict");
        return message;
    }
}
