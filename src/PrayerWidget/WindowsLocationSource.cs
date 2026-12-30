using PrayerCore;
using Windows.Devices.Geolocation;

namespace PrayerWidget;

/// <summary>Device location through Windows Location, named offline from the embedded city list.</summary>
sealed class WindowsLocationSource : ILocationSource
{
    public async Task<LocationFix?> TryGetAsync(CancellationToken ct)
    {
        try
        {
            if (await Geolocator.RequestAccessAsync() != GeolocationAccessStatus.Allowed) return null;

            var locator = new Geolocator { DesiredAccuracy = PositionAccuracy.Default };
            var pos = await locator.GetGeopositionAsync(TimeSpan.FromMinutes(30), TimeSpan.FromSeconds(10)).AsTask(ct);
            var p = pos.Coordinate.Point.Position;
            return new LocationFix(p.Latitude, p.Longitude, LocationResolver.NameFor(p.Latitude, p.Longitude));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Log.Write($"Location failed: {e.Message}");
            return null;
        }
    }
}
