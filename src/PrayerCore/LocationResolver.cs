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
            return new LocationFix(lat, lon, string.IsNullOrWhiteSpace(s.ManualName) ? NameFor(lat, lon) : s.ManualName!);

        var live = await source.TryGetAsync(ct);
        if (live is not null)
        {
            store.SaveCachedFix(live);
            return live;
        }
        return store.LoadCachedFix();
    }

    /// <summary>The time zone to show times in: the manual city's own zone when one was chosen, else this PC's.</summary>
    public static TimeZoneInfo TimeZoneFor(WidgetSettings s)
    {
        if (s.ManualLat is not null && s.ManualLon is not null && !string.IsNullOrEmpty(s.ManualTimeZoneId)
            && TimeZoneInfo.TryFindSystemTimeZoneById(s.ManualTimeZoneId, out var tz))
            return tz;
        return TimeZoneInfo.Local;
    }

    /// <summary>The nearest city's name, or the coordinates when no city is close.</summary>
    public static string NameFor(double lat, double lon, UiLanguage language = UiLanguage.English) =>
        CityFinder.Name(lat, lon, language) ?? CoordinateName(lat, lon);

    public static string CoordinateName(double lat, double lon) =>
        string.Format(CultureInfo.InvariantCulture, "{0:F2}°, {1:F2}°", lat, lon);
}
