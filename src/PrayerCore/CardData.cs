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
    string? ManualName = null,
    string? ManualTimeZoneId = null,
    UiLanguage Language = UiLanguage.Auto,
    CardColour Colour = CardColour.Accent,
    int AlertMinutes = 20,
    string BeforeModes = AlertModes.Default,
    string AtTimeModes = AlertModes.Default)
{
    /// <summary>Whether a prayer (or the last third) is notified before its time or at it: on, silent or off.</summary>
    public AlertMode AlertFor(AlertSlot slot, bool before) => AlertModes.Get(before ? BeforeModes : AtTimeModes, slot);

    public WidgetSettings WithAlert(AlertSlot slot, bool before, AlertMode mode) => before
        ? this with { BeforeModes = AlertModes.Set(BeforeModes, slot, mode) }
        : this with { AtTimeModes = AlertModes.Set(AtTimeModes, slot, mode) };
}

public record LocationFix(double Lat, double Lon, string DisplayName);

public static class CardTemplates
{
    /// <param name="colour">The Colour setting: accent-coloured text takes the board's colour of that choice.</param>
    public static string Get(WidgetSize size, bool hasLocation, bool rtl = false, CardColour colour = CardColour.Accent)
    {
        var t = Directed(Load(!hasLocation ? "NoLocation" : size.ToString()), rtl);
        return colour == CardColour.Accent ? t : t.Replace("\"color\": \"Accent\"", $"\"color\": \"{AccentColors.TextColour(colour)}\"");
    }

    /// <summary>The card shown once the Store trial has ended.</summary>
    public static string TrialEnded(bool rtl = false) => Directed(Load("TrialEnded"), rtl);

    /// <summary>Every template wraps its body in one container with "rtl": false; Arabic flips it.</summary>
    internal static string Directed(string template, bool rtl) =>
        rtl ? template.Replace("\"rtl\": false", "\"rtl\": true") : template;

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
    /// <param name="windows">The Windows display language, used when the language setting is Automatic.</param>
    /// <param name="accent">The Windows accent colour; Windows' default blue when unknown.</param>
    /// <param name="licence">The Store licence; during the trial Medium and Large show the days left. Null counts as bought.</param>
    public static string Build(DateTime nowLocal, LocationFix fix, TimeZoneInfo tz, WidgetSettings s, WidgetSize size, CultureInfo? windows = null, AccentColors? accent = null, LicenceState? licence = null)
    {
        var colors = AccentColors.For(s.Colour, accent);
        var tx = Texts.For(s.Language, windows);
        string Format(DateTime t, bool use24h) => tx.Time(t, use24h);
        var date = DateOnly.FromDateTime(nowLocal);
        PrayerDay Day(DateOnly d) => PrayerCalculator.Compute(d, fix.Lat, fix.Lon, tz, s.Method, s.Asr);
        var today = Day(date);
        PrayerDay tomorrow;
        var yesterday = Day(date.AddDays(-1));
        if (nowLocal < today.Fajr && yesterday.Isha > nowLocal)
        {
            // Summer at high latitudes: yesterday's Isha falls after midnight and has not happened yet,
            // so the prayer day has not moved on with the calendar date.
            (tomorrow, today, date) = (today, yesterday, date.AddDays(-1));
        }
        else
        {
            tomorrow = Day(date.AddDays(1));
        }

        // Before Fajr we are still in the night that began yesterday evening.
        var (midnight, lastThird) = nowLocal < today.Fajr
            ? PrayerCalculator.Night(Day(date.AddDays(-1)), today)
            : PrayerCalculator.Night(today, tomorrow);

        var list = new (string Name, string Icon, DateTime Time, bool CanBeNext)[]
        {
            (tx.Prayers[0], "fajr", today.Fajr, true), (tx.Prayers[1], "sunrise", today.Sunrise, false), (tx.Prayers[2], "dhuhr", today.Dhuhr, true),
            (tx.Prayers[3], "asr", today.Asr, true), (tx.Prayers[4], "maghrib", today.Maghrib, true), (tx.Prayers[5], "isha", today.Isha, true),
        };
        var night = new (string Name, string Icon, DateTime Time)[]
        {
            (tx.Midnight, "midnight", midnight), (tx.LastThird, "lastthird", lastThird),
        };

        int nextIdx = Array.FindIndex(list, p => p.CanBeNext && p.Time > nowLocal);
        var upcoming = list.Where(p => p.CanBeNext && p.Time > nowLocal).Select(p => (p.Name, p.Icon, p.Time))
            .Concat([(tx.Prayers[0], "fajr", tomorrow.Fajr), (tx.Prayers[2], "dhuhr", tomorrow.Dhuhr)]).ToList();
        var (nextName, nextIcon, nextTime) = upcoming[0];
        var (afterName, _, afterTime) = upcoming[1];

        // What the bar measures: from the last time on the list (last night's Isha before Fajr) to the next prayer.
        var (prevName, prevTime) = nextIdx switch
        {
            -1 => (list[5].Name, list[5].Time),
            0 => (list[5].Name, Day(date.AddDays(-1)).Isha),
            _ => list.Take(nextIdx).Where(p => p.Time <= nowLocal).Select(p => (p.Name, p.Time))
                     .LastOrDefault((list[nextIdx - 1].Name, list[nextIdx - 1].Time)),
        };
        double progress = Math.Clamp((nowLocal - prevTime) / (nextTime - prevTime), 0, 1);
        string nextIconLight = Visuals.TintedIcon(nextIcon, colors.Light), nextIconDark = Visuals.TintedIcon(nextIcon, colors.Dark);

        var data = new Dictionary<string, object?>
        {
            ["t"] = tx.Labels(),
            ["city"] = tx.Rtl ? LocationResolver.NameFor(fix.Lat, fix.Lon, UiLanguage.Arabic) : fix.DisplayName,
            ["gregorian"] = tx.Gregorian(nowLocal),
            ["shortDate"] = tx.ShortDate(nowLocal),
            ["hijri"] = tx.HijriDate(nowLocal),
            ["method"] = s.Method == Method.Auto
                ? $"{tx["automatic"]} · {CalculationMethods.DisplayName(CalculationMethods.ForLocation(tz, fix.Lat, fix.Lon), tx.Language)}"
                : CalculationMethods.DisplayName(s.Method, tx.Language),
            ["prayers"] = list.Select((p, i) => new
            {
                name = p.Name, icon = p.Icon, time = Format(p.Time, s.Use24h),
                isNext = i == nextIdx, isPast = i != nextIdx && p.Time <= nowLocal, isLater = i != nextIdx && p.Time > nowLocal,
                iconLight = i == nextIdx ? nextIconLight : Icons.DataUri(p.Icon, false, true),
                iconDark = i == nextIdx ? nextIconDark : Icons.DataUri(p.Icon, false, false),
                pillLight = Visuals.Pill(colors.Light), pillDark = Visuals.Pill(colors.Dark),
            }).ToArray(),
            ["night"] = night.Select(n => new
            {
                name = n.Name, icon = n.Icon, time = Format(n.Time, s.Use24h), isPast = n.Time <= nowLocal,
                iconLight = Icons.DataUri(n.Icon, false, true), iconDark = Icons.DataUri(n.Icon, false, false),
            }).ToArray(),
            ["next"] = new
            {
                name = nextName, icon = nextIcon, time = Format(nextTime, s.Use24h), countdown = tx.Countdown(nextTime - nowLocal),
                iconLight = nextIconLight, iconDark = nextIconDark,
            },
            ["after"] = new { name = afterName, time = Format(afterTime, s.Use24h) },
            ["trial"] = new { show = licence?.Kind == LicenceKind.Trial, text = licence?.Kind == LicenceKind.Trial ? tx.TrialLeft(licence.DaysLeft) : "" },
        };
        var ui = new Dictionary<string, object?>
        {
            ["progress"] = progress,
            ["prev"] = new { name = prevName, time = Format(prevTime, s.Use24h) },
            ["barLight"] = Visuals.Bar(progress, colors.Light, light: true, tx.Rtl),
            ["barDark"] = Visuals.Bar(progress, colors.Dark, light: false, tx.Rtl),
            ["pillLight"] = Visuals.Pill(colors.Light),
            ["pillDark"] = Visuals.Pill(colors.Dark),
            ["nextIconLight"] = nextIconLight,
            ["nextIconDark"] = nextIconDark,
        };
        if (size == WidgetSize.Medium)
        {
            var rows = (object[])data["prayers"]!;
            (ui["col1"], ui["col2"]) = (rows[..3], rows[3..]);
        }
        data["ui"] = ui;
        data["refreshIconLight"] = Icons.DataUri("refresh", false, true);
        data["refreshIconDark"] = Icons.DataUri("refresh", false, false);
        if (size == WidgetSize.Large)
        {
            data["tomorrowFajr"] = Format(tomorrow.Fajr, s.Use24h);
            data["tomorrowFajrIconLight"] = Icons.DataUri("fajr", false, true);
            data["tomorrowFajrIconDark"] = Icons.DataUri("fajr", false, false);
        }

        return JsonSerializer.Serialize(data);
    }

    public static string BuildNoLocation(WidgetSettings? s = null, CultureInfo? windows = null)
    {
        var tx = Texts.For(s?.Language ?? UiLanguage.Auto, windows);
        return JsonSerializer.Serialize(new { t = tx.Labels(), message = tx["noLocation"] });
    }

    /// <summary>The card shown in every size once the trial is over.</summary>
    public static string BuildTrialEnded(WidgetSettings? s = null, CultureInfo? windows = null)
    {
        var tx = Texts.For(s?.Language ?? UiLanguage.Auto, windows);
        return JsonSerializer.Serialize(new { t = tx.Labels(), title = tx["trialEndedTitle"], message = tx["trialEndedBody"] });
    }
}
