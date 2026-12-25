using Avalonia.Media.Imaging;

namespace CMACR.Models;

public sealed record VehicleTile(string Id, string DisplayName, int LiveryCount, int SetupCount, Bitmap? Image, bool ShowSetupCount = true, int LibraryLiveryCount = 0)
{
    public bool SetupOnly { get; init; }
    public bool HasImage => Image is not null;
    public bool ShowLiveryCount => !ShowSetupCount;
    public string CountsLabel => SetupOnly ? LocalizationService.Get("setup.vehicle.count", SetupCount) : LocalizationService.Get("vehicle.counts", LiveryCount, SetupCount);
    public string LiveryCountsLabel => LocalizationService.Get("vehicle.livery.counts", LiveryCount, LibraryLiveryCount);
}
