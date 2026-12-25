using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CMACR;
public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CM-ACR", "settings.json");
            string? language = null;
            try
            {
                if (File.Exists(settingsPath))
                    language = JsonNode.Parse(File.ReadAllText(settingsPath))?["Language"]?.GetValue<string>();
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
                    File.WriteAllText(settingsPath, new JsonObject { ["Language"] = LocalizationService.DetectFirstRunLanguage() }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                }
            }
            catch { }
            var firstRunLanguage = language ?? LocalizationService.DetectFirstRunLanguage();
            LocalizationService.Initialize(firstRunLanguage);
            if (language is null)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
                    var settings = File.Exists(settingsPath) ? JsonNode.Parse(File.ReadAllText(settingsPath)) as JsonObject ?? new JsonObject() : new JsonObject();
                    settings["Language"] = firstRunLanguage;
                    File.WriteAllText(settingsPath, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                }
                catch { }
            }
            desktop.MainWindow = new MainWindow();
        }
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime finalDesktop)
            finalDesktop.MainWindow?.Show();
    }
}
