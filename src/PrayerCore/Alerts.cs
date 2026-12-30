using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace PrayerCore;

/// <summary>How one notification is delivered.</summary>
public enum AlertMode { On, Silent, Off }

/// <summary>What can be notified: the five prayers and the last third of the night.</summary>
public enum AlertSlot { Fajr, Dhuhr, Asr, Maghrib, Isha, LastThird }

/// <summary>
/// The choices for every slot kept as one short string, one letter per slot in <see cref="AlertSlot"/> order:
/// O = on, S = silent, X = off. Easy to store and forgiving of old or damaged values.
/// </summary>
public static class AlertModes
{
    /// <summary>The five prayers on, the last third off (it falls in the middle of the night).</summary>
    public const string Default = "OOOOOX";

    public static AlertMode Get(string? codes, AlertSlot slot)
    {
        int i = (int)slot;
        char c = codes is not null && i < codes.Length ? codes[i] : Default[i];
        return c switch { 'S' => AlertMode.Silent, 'X' => AlertMode.Off, 'O' => AlertMode.On, _ => Get(Default, slot) };
    }

    public static string Set(string? codes, AlertSlot slot, AlertMode mode)
    {
        var chars = Enum.GetValues<AlertSlot>().Select(s => Code(Get(codes, s))).ToArray();
        chars[(int)slot] = Code(mode);
        return new string(chars);
    }

    static char Code(AlertMode m) => m switch { AlertMode.Silent => 'S', AlertMode.Off => 'X', _ => 'O' };
}

/// <param name="Id">Short (Windows allows few characters) and stable: the same notification gets the same id, so unchanged plans are not rescheduled.</param>
/// <param name="LocalTime">Wall-clock time at the location.</param>
/// <param name="DeliverAt">The same moment as an absolute time, for Windows to schedule.</param>
/// <param name="Silent">Shown without a sound.</param>
public sealed record PrayerAlert(string Id, DateTime LocalTime, DateTimeOffset DeliverAt, string Title, string Body, bool Silent = false);

/// <summary>
/// Plans the notifications before each prayer and at prayer time. Windows delivers scheduled notifications
/// even when the widget is not running, so a few days are planned ahead.
/// </summary>
public static class AlertPlanner
{
    /// <summary>The "Notify before prayer" choices, in minutes (0 = off).</summary>
    public static readonly int[] LeadChoices = [0, 5, 10, 15, 20, 30];
    public const int DaysAhead = 3;

    public static IReadOnlyList<PrayerAlert> Plan(DateTime nowLocal, LocationFix fix, TimeZoneInfo tz, WidgetSettings s, CultureInfo? windows = null)
    {
        var tx = Texts.For(s.Language, windows);
        string city = tx.Rtl ? LocationResolver.NameFor(fix.Lat, fix.Lon, UiLanguage.Arabic) : fix.DisplayName;
        var alerts = new List<PrayerAlert>();
        var today = DateOnly.FromDateTime(nowLocal);
        PrayerDay Day(int d) => PrayerCalculator.Compute(today.AddDays(d), fix.Lat, fix.Lon, tz, s.Method, s.Asr);

        void Add(AlertSlot slot, DateTime time, string name, string atTitle)
        {
            string body = $"{tx.Time(time, s.Use24h)} · {city}";
            var before = s.AlertFor(slot, before: true);
            if (s.AlertMinutes > 0 && before != AlertMode.Off && time.AddMinutes(-s.AlertMinutes) > nowLocal)
                alerts.Add(Make(time.AddMinutes(-s.AlertMinutes), tx.AlertSoon(name, s.AlertMinutes), body, before == AlertMode.Silent, tz));
            var at = s.AlertFor(slot, before: false);
            if (at != AlertMode.Off && time > nowLocal)
                alerts.Add(Make(time, atTitle, body, at == AlertMode.Silent, tz));
        }

        var previous = Day(-1); // the night that began yesterday may still have its last third ahead
        for (int d = 0; d < DaysAhead; d++)
        {
            var day = Day(d);
            Add(AlertSlot.LastThird, PrayerCalculator.Night(previous, day).LastThird, tx.LastThird, tx["lastThirdBegun"]);
            (AlertSlot Slot, string Name, DateTime Time)[] prayers =
            [
                (AlertSlot.Fajr, tx.Prayers[0], day.Fajr), (AlertSlot.Dhuhr, tx.Prayers[2], day.Dhuhr), (AlertSlot.Asr, tx.Prayers[3], day.Asr),
                (AlertSlot.Maghrib, tx.Prayers[4], day.Maghrib), (AlertSlot.Isha, tx.Prayers[5], day.Isha),
            ];
            foreach (var (slot, name, time) in prayers) Add(slot, time, name, tx.AlertNow(name));
            previous = day;
        }
        return alerts.OrderBy(a => a.LocalTime).ToList();
    }

    static PrayerAlert Make(DateTime local, string title, string body, bool silent, TimeZoneInfo tz)
    {
        local = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0); // on the minute, like the card
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{local:O}|{title}|{body}|{silent}"));
        // 8 characters: Windows refuses longer ids for scheduled notifications.
        return new(Convert.ToHexString(hash, 0, 4), local, new DateTimeOffset(local, tz.GetUtcOffset(local)), title, body, silent);
    }

    /// <summary>The notification's content. Selecting it opens the Widgets board.</summary>
    public static string ToastXml(PrayerAlert a) =>
        new XElement("toast",
            new XAttribute("launch", "ms-widgetboard:"),
            new XAttribute("activationType", "protocol"),
            new XElement("visual",
                new XElement("binding", new XAttribute("template", "ToastGeneric"),
                    new XElement("text", a.Title),
                    new XElement("text", a.Body))),
            a.Silent ? new XElement("audio", new XAttribute("silent", "true")) : null).ToString(SaveOptions.DisableFormatting);
}
