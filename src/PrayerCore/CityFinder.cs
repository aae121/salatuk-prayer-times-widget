using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace PrayerCore;

/// <summary>A city from the built-in list. Id is its position in the list, stable for one build.</summary>
public record CityMatch(int Id, string Name, string Country, double Lat, double Lon, string TimeZone, long Population)
{
    public string DisplayName => $"{Name}, {Country}";
}

/// <summary>
/// Offline city names and search over the embedded GeoNames list (cities15000, CC BY 4.0,
/// https://www.geonames.org/). Windows' own reverse geocoding needs a Bing Maps key, and the location
/// never leaves the PC this way.
/// </summary>
public static class CityFinder
{
    const double NearKm = 30;   // further than this: "Near <city>"
    const double MaxKm = 100;   // further than this: no name (the caller shows coordinates)
    const double KmPerDegree = 111.195;

    // Keys: normalized search names; the first Primary of them are the real name (and its plain-letter form).
    sealed record City(string Name, string CountryCode, double Lat, double Lon, long Population, string TimeZone, string[] Keys, int Primary);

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
        string name = $"{best.Name}, {CountryName(best.CountryCode)}";
        return bestKm > NearKm ? "Near " + name : name;
    }

    /// <summary>
    /// Cities whose name (in English, plain letters or Arabic) matches the text: whole-name matches first,
    /// then names starting with it, then names with a word starting with it, then names containing it.
    /// At each level a city's real name beats its other names (old or foreign spellings); bigger cities first.
    /// </summary>
    public static IReadOnlyList<CityMatch> Search(string? text, int max = 5)
    {
        string q = Normalize(text ?? "");
        if (q.Length == 0 || max <= 0) return [];
        var cities = Cities.Value;
        var hits = new List<(int Rank, long Pop, int Id)>();
        for (int i = 0; i < cities.Length; i++)
        {
            int rank = int.MaxValue;
            var keys = cities[i].Keys;
            for (int k = 0; k < keys.Length; k++)
            {
                string key = keys[k];
                int level = key == q ? 0
                    : key.StartsWith(q, StringComparison.Ordinal) ? 1
                    : key.Contains(" " + q, StringComparison.Ordinal) || key.Contains("-" + q, StringComparison.Ordinal) ? 2
                    : q.Length >= 3 && key.Contains(q, StringComparison.Ordinal) ? 3
                    : -1;
                if (level < 0) continue;
                int r = level * 2 + (k < cities[i].Primary ? 0 : 1);
                if (r < rank) rank = r;
            }
            if (rank != int.MaxValue) hits.Add((rank, cities[i].Population, i));
        }
        return hits.OrderBy(h => h.Rank).ThenByDescending(h => h.Pop).Take(max).Select(h => Match(h.Id)).ToList();
    }

    public static CityMatch? Get(int id) => id >= 0 && id < Cities.Value.Length ? Match(id) : null;

    static CityMatch Match(int id)
    {
        var c = Cities.Value[id];
        return new CityMatch(id, c.Name, CountryName(c.CountryCode), c.Lat, c.Lon, c.TimeZone, c.Population);
    }

    /// <summary>Great-circle distance (haversine); correct across the date line.</summary>
    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        double r(double deg) => deg * Math.PI / 180;
        double dLat = r(lat2 - lat1), dLon = r(lon2 - lon1);
        double a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(r(lat1)) * Math.Cos(r(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * 6371.0 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Lower case, no accents or Arabic diacritics, Arabic letter variants folded, single spaces.</summary>
    internal static string Normalize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            char c = ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                'ـ' => '\0', // tatweel
                _ => ch,
            };
            if (c == '\0') continue;
            if (char.IsWhiteSpace(c)) { if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' '); continue; }
            sb.Append(c);
        }
        return sb.ToString().TrimEnd();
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
            // name, ascii name, country, lat, lon, population, time zone, alternate names (|-separated)
            var f = line.Split('\t');
            if (f.Length < 8) continue;
            var primary = new[] { f[0], f[1] }.Where(k => k.Length > 0).Select(Normalize).Where(k => k.Length > 0).Distinct().ToArray();
            var others = f[7].Split('|').Where(k => k.Length > 0).Select(Normalize).Where(k => k.Length > 0 && !primary.Contains(k));
            var keys = primary.Concat(others).Distinct().ToArray();
            list.Add(new City(f[0], f[2],
                double.Parse(f[3], CultureInfo.InvariantCulture), double.Parse(f[4], CultureInfo.InvariantCulture),
                long.Parse(f[5], CultureInfo.InvariantCulture), f[6], keys, primary.Length));
        }
        return [.. list];
    }
}
