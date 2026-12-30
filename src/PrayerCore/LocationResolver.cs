using System.Globalization;

namespace PrayerCore;

public interface ILocationSource
{
    /// <summary>Returns the device's current location, or null if unavailable or denied.</summary>
    Task<LocationFix?> TryGetAsync(CancellationToken ct);
}

/// <summary>Picks the location to use: manual override, then live fix (cached), then last cached fix.</summary>
public class LocationResolver(ILocationSource source, SettingsStore store)
{
    public async Task<LocationFix?> ResolveAsync(WidgetSettings s, CancellationToken ct)
    {
        if (s.ManualLat is double lat && s.ManualLon is double lon)
            return new LocationFix(lat, lon, string.IsNullOrWhiteSpace(s.ManualName) ? CoordinateName(lat, lon) : s.ManualName!);

        var live = await source.TryGetAsync(ct);
        if (live is not null)
        {
            store.SaveCachedFix(live);
            return live;
        }
        return store.LoadCachedFix();
    }

    public static string CoordinateName(double lat, double lon) =>
        string.Format(CultureInfo.InvariantCulture, "{0:F2}°, {1:F2}°", lat, lon);
}
