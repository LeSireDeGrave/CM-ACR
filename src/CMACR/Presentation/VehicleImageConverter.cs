using System.Collections.Concurrent;
using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Media;
using Avalonia.Platform;

namespace CMACR.Presentation;

public sealed class VehicleImageConverter : IValueConverter
{
    static readonly ConcurrentDictionary<string, Bitmap> images = new(StringComparer.OrdinalIgnoreCase);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var id = value?.ToString() ?? "";
        var asset = MainWindow.VehicleAssetName(id);
        if (asset is null) return null!;
        return images.GetOrAdd(asset, name => new Bitmap(AssetLoader.Open(new Uri($"avares://CM-ACR/Assets/{name}"))));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
}

public sealed class VehicleImageMissingConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
}

public sealed class StageThumbnailConverter : IValueConverter
{
    static readonly ConcurrentDictionary<string, Bitmap> images = new(StringComparer.OrdinalIgnoreCase);
    static readonly string fallback = "module-rallies.png";

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = value as string;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) path = fallback;
        if (path.Equals(fallback, StringComparison.OrdinalIgnoreCase))
            return images.GetOrAdd(fallback, name => new Bitmap(AssetLoader.Open(new Uri($"avares://CM-ACR/Assets/{name}"))));
        try { return images.GetOrAdd(path, name => new Bitmap(name)); }
        catch { return images.GetOrAdd(fallback, name => new Bitmap(AssetLoader.Open(new Uri($"avares://CM-ACR/Assets/{name}")))); }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
}

public sealed class LiveryThumbnailConverter : IValueConverter
{
    static readonly ConcurrentDictionary<string, Bitmap> images = new(StringComparer.OrdinalIgnoreCase);
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = value as string;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null!;
        try { return images.GetOrAdd(path, name => new Bitmap(name)); } catch { return null!; }
    }
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
}

public sealed class StageStateBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var state = value?.ToString() ?? "";
        var light = Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Light;
        var color = state.StartsWith("Installé", StringComparison.OrdinalIgnoreCase) || state.Equals("installed", StringComparison.OrdinalIgnoreCase) ? (light ? "#176B3B" : "#31C77A") : state.Equals("Désactivé", StringComparison.OrdinalIgnoreCase) ? (light ? "#815000" : "#F0B44D") : state.Contains("incompatible", StringComparison.OrdinalIgnoreCase) || state.Contains("manquant", StringComparison.OrdinalIgnoreCase) || state.Contains("erreur", StringComparison.OrdinalIgnoreCase) || state.Equals("modified", StringComparison.OrdinalIgnoreCase) || state.Equals("missing", StringComparison.OrdinalIgnoreCase) ? (light ? "#B42318" : "#D83936") : (light ? "#535E67" : "#A9B2BC");
        return Brush.Parse(color);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
}
