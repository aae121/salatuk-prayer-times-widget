using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>Notifications before each prayer and at prayer time, scheduled ahead with Windows.</summary>
public class AlertTests
{
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static readonly LocationFix CairoFix = new(30.0444, 31.2357, "Cairo, Egypt");
    static readonly DateTime Afternoon = new(2027, 1, 15, 13, 45, 0); // Asr 2:58 PM, Maghrib 5:17 PM, Isha 6:39 PM

    static IReadOnlyList<PrayerAlert> Plan(DateTime now, WidgetSettings? s = null) =>
        AlertPlanner.Plan(now, CairoFix, Cairo, s ?? new WidgetSettings());

    [Fact]
    public void By_default_alerts_20_minutes_before_and_at_prayer_time()
    {
        var s = new WidgetSettings();
        Assert.Equal(20, s.AlertMinutes);
        Assert.True(s.AlertAtTime);

        var plan = Plan(Afternoon);
        Assert.Equal(new DateTime(2027, 1, 15, 14, 38, 0), plan[0].LocalTime);
        Assert.Equal("Asr in 20 minutes", plan[0].Title);
        Assert.Equal("2:58 PM · Cairo, Egypt", plan[0].Body);
        Assert.Equal(new DateTime(2027, 1, 15, 14, 58, 0), plan[1].LocalTime);
        Assert.Equal("It's time for Asr", plan[1].Title);
        Assert.Equal("Maghrib in 20 minutes", plan[2].Title);
    }

    [Fact]
    public void Nothing_is_scheduled_in_the_past()
    {
        var plan = Plan(new DateTime(2027, 1, 15, 14, 45, 0)); // the reminder for Asr (2:38) has passed
        Assert.Equal("It's time for Asr", plan[0].Title);
        Assert.All(plan, a => Assert.True(a.LocalTime > new DateTime(2027, 1, 15, 14, 45, 0)));
    }

    [Fact]
    public void Covers_the_five_prayers_for_three_days_without_sunrise()
    {
        var plan = Plan(Afternoon);
        Assert.Equal(6 + 10 + 10, plan.Count); // Asr, Maghrib, Isha today, then five prayers on each of two days, twice each
        Assert.DoesNotContain(plan, a => a.Title.Contains("Sunrise"));
        Assert.Equal(plan.Count, plan.Select(a => a.Id).Distinct().Count());
        Assert.All(plan, a => Assert.InRange(a.Id.Length, 1, 8)); // Windows refuses longer ids for scheduled notifications (0x803E0120)
        Assert.Equal(plan.Select(a => a.Id), Plan(Afternoon).Select(a => a.Id)); // stable, so rescheduling can be skipped
        Assert.True(plan.Zip(plan.Skip(1)).All(p => p.First.LocalTime <= p.Second.LocalTime));
    }

    [Fact]
    public void Each_kind_can_be_turned_off()
    {
        Assert.Empty(Plan(Afternoon, new WidgetSettings(AlertMinutes: 0, AlertAtTime: false)));
        Assert.All(Plan(Afternoon, new WidgetSettings(AlertMinutes: 0)), a => Assert.StartsWith("It's time for", a.Title));
        Assert.All(Plan(Afternoon, new WidgetSettings(AlertAtTime: false)), a => Assert.Contains(" in 20 minutes", a.Title));
        Assert.Equal(new DateTime(2027, 1, 15, 14, 48, 0), Plan(Afternoon, new WidgetSettings(AlertMinutes: 10))[0].LocalTime);
    }

    [Fact]
    public void Arabic_notifications()
    {
        var s = new WidgetSettings(Language: UiLanguage.Arabic);
        var plan = Plan(Afternoon, s);
        Assert.Equal("العصر بعد ٢٠ دقيقة", plan[0].Title);
        Assert.Equal("٢:٥٨ م · القاهرة، مصر", plan[0].Body);
        Assert.Equal("حان وقت صلاة العصر", plan[1].Title);
        Assert.Equal("العصر بعد ٥ دقائق", Plan(Afternoon, s with { AlertMinutes = 5 })[0].Title);
        Assert.Equal("العصر بعد ١٠ دقائق", Plan(Afternoon, s with { AlertMinutes = 10 })[0].Title);
    }

    [Fact]
    public void Delivery_time_is_in_the_locations_time_zone()
    {
        var a = Plan(Afternoon)[0];
        Assert.Equal(new DateTimeOffset(2027, 1, 15, 14, 38, 0, TimeSpan.FromHours(2)), a.DeliverAt);
    }

    [Fact]
    public void Notification_opens_the_widgets_board()
    {
        var xml = XDocument.Parse(AlertPlanner.ToastXml(new PrayerAlert("x", Afternoon, DateTimeOffset.Now, "Asr <soon> & \"now\"", "2:58 PM")));
        Assert.Equal("ms-widgetboard:", xml.Root!.Attribute("launch")!.Value);
        Assert.Equal("protocol", xml.Root.Attribute("activationType")!.Value);
        var texts = xml.Descendants("text").Select(t => t.Value).ToArray();
        Assert.Equal(["Asr <soon> & \"now\"", "2:58 PM"], texts);
    }

    [Theory]
    [InlineData("10", "true", 10, true)]
    [InlineData("0", "false", 0, false)]
    [InlineData("7", "false", 20, false)] // not one of the choices: keep the current value
    public void Settings_are_saved(string minutes, string atTime, int expectedMinutes, bool expectedAtTime)
    {
        var s = CustomizeForm.Parse($$"""{"alertMinutes":"{{minutes}}","alertAtTime":"{{atTime}}"}""", new WidgetSettings());
        Assert.Equal((expectedMinutes, expectedAtTime), (s.AlertMinutes, s.AlertAtTime));
    }

    [Fact]
    public void Settings_page_offers_the_notification_choices()
    {
        var d = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings())).RootElement;
        Assert.Equal("20", d.GetProperty("alertMinutes").GetString());
        Assert.Equal("true", d.GetProperty("alertAtTime").GetString());
        Assert.Equal(["0", "5", "10", "15", "20", "30"], d.GetProperty("alertChoices").EnumerateArray().Select(c => c.GetProperty("value").GetString()!).ToArray());
        Assert.Equal("Off", d.GetProperty("alertChoices")[0].GetProperty("title").GetString());
        Assert.Equal("20 minutes", d.GetProperty("alertChoices")[4].GetProperty("title").GetString());

        var ar = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(Language: UiLanguage.Arabic))).RootElement;
        Assert.Equal("١٥ دقيقة", ar.GetProperty("alertChoices")[3].GetProperty("title").GetString());

        var t = CustomizeForm.Template(CustomizePage.Settings);
        Assert.Contains("\"id\": \"alertMinutes\"", t);
        Assert.Contains("\"id\": \"alertAtTime\"", t);
    }

    [Fact]
    public void Settings_page_says_when_Windows_has_notifications_turned_off()
    {
        var on = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings())).RootElement;
        Assert.False(on.GetProperty("notificationsOff").GetBoolean());
        var off = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(), notificationsOff: true)).RootElement;
        Assert.True(off.GetProperty("notificationsOff").GetBoolean());
        Assert.Equal("Notifications for Salatuk are turned off in Windows.", off.GetProperty("t").GetProperty("notificationsOff").GetString());
        var ar = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(Language: UiLanguage.Arabic), notificationsOff: true)).RootElement;
        Assert.Equal("فتح إعدادات الإشعارات", ar.GetProperty("t").GetProperty("openNotificationSettings").GetString());

        var t = CustomizeForm.Template(CustomizePage.Settings);
        Assert.Contains("\"$when\": \"${notificationsOff}\"", t);
        Assert.Contains("\"verb\": \"openNotificationSettings\"", t);
    }
}
