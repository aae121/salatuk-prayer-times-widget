using PrayerCore;
using Windows.Devices.Geolocation;
using Windows.Services.Maps;

namespace PrayerWidget;

/// <summary>Device location through Windows Location, with a best-effort city name.</summary>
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
            return new LocationFix(p.Latitude, p.Longitude, await NameAsync(pos.Coordinate.Point) ?? LocationResolver.CoordinateName(p.Latitude, p.Longitude));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Log.Write($"Location failed: {e.Message}");
            return null;
        }
    }

    static async Task<string?> NameAsync(Geopoint point)
    {
        try
        {
            var r = await MapLocationFinder.FindLocationsAtAsync(point);
            if (r.Status != MapLocationFinderStatus.Success || r.Locations.Count == 0) return null;
            var a = r.Locations[0].Address;
            var town = string.IsNullOrEmpty(a.Town) ? a.Region : a.Town;
            return string.IsNullOrEmpty(town) ? null : string.IsNullOrEmpty(a.Country) ? town : $"{town}, {a.Country}";
        }
        catch (Exception e)
        {
            Log.Write($"Reverse geocoding failed: {e.Message}");
            return null;
        }
    }
}
