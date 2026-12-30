using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace PrayerCore;

/// <param name="Id">Short (Windows allows few characters) and stable: the same notification gets the same id, so unchanged plans are not rescheduled.</param>
/// <param name="LocalTime">Wall-clock time at the location.</param>
/// <param name="DeliverAt">The same moment as an absolute time, for Windows to schedule.</param>
public sealed record PrayerAlert(string Id, DateTime LocalTime, DateTimeOffset DeliverAt, string Title, string Body);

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
        for (int d = 0; d < DaysAhead; d++)
        {
            var day = PrayerCalculator.Compute(today.AddDays(d), fix.Lat, fix.Lon, tz, s.Method, s.Asr);
            var prayers = new (string Name, DateTime Time)[]
            {
                (tx.Prayers[0], day.Fajr), (tx.Prayers[2], day.Dhuhr), (tx.Prayers[3], day.Asr), (tx.Prayers[4], day.Maghrib), (tx.Prayers[5], day.Isha),
            };
            foreach (var (name, time) in prayers)
            {
                string body = $"{tx.Time(time, s.Use24h)} · {city}";
                if (s.AlertMinutes > 0 && time.AddMinutes(-s.AlertMinutes) > nowLocal)
                    alerts.Add(Make(time.AddMinutes(-s.AlertMinutes), tx.AlertSoon(name, s.AlertMinutes), body, tz));
                if (s.AlertAtTime && time > nowLocal)
                    alerts.Add(Make(time, tx.AlertNow(name), body, tz));
            }
        }
        return alerts.OrderBy(a => a.LocalTime).ToList();
    }

    static PrayerAlert Make(DateTime local, string title, string body, TimeZoneInfo tz)
    {
        local = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0); // on the minute, like the card
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{local:O}|{title}|{body}"));
        // 8 characters: Windows refuses longer ids for scheduled notifications.
        return new(Convert.ToHexString(hash, 0, 4), local, new DateTimeOffset(local, tz.GetUtcOffset(local)), title, body);
    }

    /// <summary>The notification's content. Selecting it opens the Widgets board.</summary>
    public static string ToastXml(PrayerAlert a) =>
        new XElement("toast",
            new XAttribute("launch", "ms-widgetboard:"),
            new XAttribute("activationType", "protocol"),
            new XElement("visual",
                new XElement("binding", new XAttribute("template", "ToastGeneric"),
                    new XElement("text", a.Title),
                    new XElement("text", a.Body)))).ToString(SaveOptions.DisableFormatting);
}
