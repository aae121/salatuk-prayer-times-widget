using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace PrayerCore;

public enum WidgetSize { Small, Medium, Large }

public record WidgetSettings(
    Method Method = Method.Egyptian,
    AsrMethod Asr = AsrMethod.Standard,
    bool Use24h = false,
    double? ManualLat = null,
    double? ManualLon = null,
    string? ManualName = null);

public record LocationFix(double Lat, double Lon, string DisplayName);

public static class CardTemplates
{
    public static string Get(WidgetSize size, bool hasLocation) =>
        Load(!hasLocation ? "NoLocation" : size.ToString());

    internal static string Load(string name)
    {
        var asm = typeof(CardTemplates).Assembly;
        using var s = asm.GetManifestResourceStream($"PrayerCore.Templates.{name}.json")
            ?? throw new InvalidOperationException($"Missing template {name}");
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }
}

/// <summary>Builds the JSON data object that the Adaptive Card templates bind to.</summary>
public static class CardData
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly UmAlQuraCalendar Hijri = new();
    static readonly string[] HijriMonths =
    [
        "Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Ula", "Jumada al-Akhirah",
        "Rajab", "Shaban", "Ramadan", "Shawwal", "Dhu al-Qadah", "Dhu al-Hijjah",
    ];

    public static string Build(DateTime nowLocal, LocationFix fix, TimeZoneInfo tz, WidgetSettings s, WidgetSize size)
    {
        var date = DateOnly.FromDateTime(nowLocal);
        var today = PrayerCalculator.Compute(date, fix.Lat, fix.Lon, tz, s.Method, s.Asr);
        var tomorrow = PrayerCalculator.Compute(date.AddDays(1), fix.Lat, fix.Lon, tz, s.Method, s.Asr);

        var list = new (string Name, DateTime Time, bool CanBeNext)[]
        {
            ("Fajr", today.Fajr, true), ("Sunrise", today.Sunrise, false), ("Dhuhr", today.Dhuhr, true),
            ("Asr", today.Asr, true), ("Maghrib", today.Maghrib, true), ("Isha", today.Isha, true),
        };

        int nextIdx = Array.FindIndex(list, p => p.CanBeNext && p.Time > nowLocal);
        var (nextName, nextTime) = nextIdx >= 0 ? (list[nextIdx].Name, list[nextIdx].Time) : ("Fajr", tomorrow.Fajr);

        var data = new Dictionary<string, object?>
        {
            ["city"] = fix.DisplayName,
            ["gregorian"] = nowLocal.ToString("dddd, d MMMM yyyy", Inv),
            ["hijri"] = HijriDate(nowLocal),
            ["method"] = CalculationMethods.DisplayName(s.Method),
            ["prayers"] = list.Select((p, i) => new { name = p.Name, time = Format(p.Time, s.Use24h), isNext = i == nextIdx }).ToArray(),
            ["next"] = new { name = nextName, time = Format(nextTime, s.Use24h), countdown = Countdown(nextTime - nowLocal) },
        };
        if (size == WidgetSize.Large) data["tomorrowFajr"] = Format(tomorrow.Fajr, s.Use24h);

        return JsonSerializer.Serialize(data);
    }

    public static string BuildNoLocation() => JsonSerializer.Serialize(new
    {
        message = "Turn on location to see prayer times for where you are.",
    });

    internal static string Format(DateTime t, bool use24h) => t.ToString(use24h ? "HH:mm" : "h:mm tt", Inv);

    internal static string Countdown(TimeSpan remaining)
    {
        if (remaining.TotalMinutes < 1) return "now";
        int total = (int)Math.Ceiling(remaining.TotalMinutes);
        int h = total / 60, m = total % 60;
        return h == 0 ? $"in {m}m" : m == 0 ? $"in {h}h" : $"in {h}h {m}m";
    }

    static string HijriDate(DateTime d) =>
        $"{Hijri.GetDayOfMonth(d)} {HijriMonths[Hijri.GetMonth(d) - 1]} {Hijri.GetYear(d)}";
}
