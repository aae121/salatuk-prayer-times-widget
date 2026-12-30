using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace PrayerCore;

public enum WidgetSize { Small, Medium, Large }

public record WidgetSettings(
    Method Method = Method.Auto,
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

        // Before Fajr we are still in the night that began yesterday evening.
        var (midnight, lastThird) = nowLocal < today.Fajr
            ? PrayerCalculator.Night(PrayerCalculator.Compute(date.AddDays(-1), fix.Lat, fix.Lon, tz, s.Method, s.Asr), today)
            : PrayerCalculator.Night(today, tomorrow);

        var list = new (string Name, string Icon, DateTime Time, bool CanBeNext)[]
        {
            ("Fajr", "fajr", today.Fajr, true), ("Sunrise", "sunrise", today.Sunrise, false), ("Dhuhr", "dhuhr", today.Dhuhr, true),
            ("Asr", "asr", today.Asr, true), ("Maghrib", "maghrib", today.Maghrib, true), ("Isha", "isha", today.Isha, true),
        };
        var night = new (string Name, string Icon, DateTime Time)[]
        {
            ("Midnight", "midnight", midnight), ("Last third", "lastthird", lastThird),
        };

        int nextIdx = Array.FindIndex(list, p => p.CanBeNext && p.Time > nowLocal);
        var upcoming = list.Where(p => p.CanBeNext && p.Time > nowLocal).Select(p => (p.Name, p.Time))
            .Concat([("Fajr", tomorrow.Fajr), ("Dhuhr", tomorrow.Dhuhr)]).ToList();
        var (nextName, nextTime) = upcoming[0];
        var (afterName, afterTime) = upcoming[1];

        var data = new Dictionary<string, object?>
        {
            ["city"] = fix.DisplayName,
            ["gregorian"] = nowLocal.ToString("dddd, d MMMM yyyy", Inv),
            ["shortDate"] = nowLocal.ToString("ddd d MMM", Inv),
            ["hijri"] = HijriDate(nowLocal),
            ["method"] = s.Method == Method.Auto
                ? $"Automatic · {CalculationMethods.DisplayName(CalculationMethods.ForTimeZone(tz))}"
                : CalculationMethods.DisplayName(s.Method),
            ["prayers"] = list.Select((p, i) => new
            {
                name = p.Name, icon = p.Icon, time = Format(p.Time, s.Use24h),
                isNext = i == nextIdx, isPast = p.Time <= nowLocal,
            }).ToArray(),
            ["night"] = night.Select(n => new { name = n.Name, icon = n.Icon, time = Format(n.Time, s.Use24h), isPast = n.Time <= nowLocal }).ToArray(),
            ["next"] = new { name = nextName, icon = nextName.ToLowerInvariant(), time = Format(nextTime, s.Use24h), countdown = Countdown(nextTime - nowLocal) },
            ["after"] = new { name = afterName, time = Format(afterTime, s.Use24h) },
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
