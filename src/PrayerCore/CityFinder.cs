using System.Globalization;
using System.IO.Compression;

namespace PrayerCore;

/// <summary>
/// Offline city names: the nearest place in the embedded GeoNames list (cities15000, CC BY 4.0,
/// https://www.geonames.org/). Windows' own reverse geocoding needs a Bing Maps key, and the location
/// never leaves the PC this way.
/// </summary>
public static class CityFinder
{
    const double NearKm = 30;   // further than this: "Near <city>"
    const double MaxKm = 100;   // further than this: no name (the caller shows coordinates)
    const double KmPerDegree = 111.195;

    sealed record City(string Name, string Country, double Lat, double Lon);

    static readonly Lazy<City[]> Cities = new(Load);

    public static string? Name(double lat, double lon)
    {
        City? best = null;
        double bestKm = double.MaxValue;
        foreach (var c in Cities.Value)
        {
            if (Math.Abs(c.Lat - lat) * KmPerDegree >= bestKm) continue; // can't beat the current best
            double km = DistanceKm(lat, lon, c.Lat, c.Lon);
            if (km < bestKm) (best, bestKm) = (c, km);
        }
        if (best is null || bestKm > MaxKm) return null;
        string name = $"{best.Name}, {CountryName(best.Country)}";
        return bestKm > NearKm ? "Near " + name : name;
    }

    /// <summary>Great-circle distance (haversine); correct across the date line.</summary>
    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        double r(double deg) => deg * Math.PI / 180;
        double dLat = r(lat2 - lat1), dLon = r(lon2 - lon1);
        double a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(r(lat1)) * Math.Cos(r(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * 6371.0 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    static string CountryName(string code)
    {
        try { return new RegionInfo(code).EnglishName; }
        catch (ArgumentException) { return code; }
    }

    static City[] Load()
    {
        using var s = typeof(CityFinder).Assembly.GetManifestResourceStream("PrayerCore.Data.cities.tsv.gz")
            ?? throw new InvalidOperationException("Missing city list");
        using var gz = new GZipStream(s, CompressionMode.Decompress);
        using var reader = new StreamReader(gz);
        var list = new List<City>(32_000);
        while (reader.ReadLine() is { } line)
        {
            var f = line.Split('\t');
            if (f.Length < 4) continue;
            list.Add(new City(f[0], f[1], double.Parse(f[2], CultureInfo.InvariantCulture), double.Parse(f[3], CultureInfo.InvariantCulture)));
        }
        return [.. list];
    }
}
