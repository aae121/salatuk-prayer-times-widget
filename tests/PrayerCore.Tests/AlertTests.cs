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
    static readonly DateTime Afternoon = new(2027, 1, 15, 13, 45, 0); // Asr 2:58 PM, Maghrib 5:17 PM, Isha 6:39 PM, last third 1:47 AM

    static IReadOnlyList<PrayerAlert> Plan(DateTime now, WidgetSettings? s = null) =>
        AlertPlanner.Plan(now, CairoFix, Cairo, s ?? new WidgetSettings());

    [Fact]
    public void By_default_alerts_20_minutes_before_and_at_prayer_time()
    {
        var s = new WidgetSettings();
        Assert.Equal(20, s.AlertMinutes);

        var plan = Plan(Afternoon);
        Assert.Equal(new DateTime(2027, 1, 15, 14, 38, 0), plan[0].LocalTime);
        Assert.Equal("Asr in 20 minutes", plan[0].Title);
        Assert.Equal("2:58 PM · Cairo, Egypt", plan[0].Body);
        Assert.False(plan[0].Silent);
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
        Assert.DoesNotContain(plan, a => a.Title.Contains("third")); // the last third is off unless chosen
        Assert.Equal(plan.Count, plan.Select(a => a.Id).Distinct().Count());
        Assert.All(plan, a => Assert.InRange(a.Id.Length, 1, 8)); // Windows refuses longer ids for scheduled notifications (0x803E0120)
        Assert.Equal(plan.Select(a => a.Id), Plan(Afternoon).Select(a => a.Id)); // stable, so rescheduling can be skipped
        Assert.True(plan.Zip(plan.Skip(1)).All(p => p.First.LocalTime <= p.Second.LocalTime));
    }

    [Fact]
    public void Each_prayer_has_its_own_choices_for_before_and_at_time()
    {
        var s = new WidgetSettings();
        Assert.Equal(AlertMode.On, s.AlertFor(AlertSlot.Asr, before: true));
        Assert.Equal(AlertMode.Off, s.AlertFor(AlertSlot.LastThird, before: false));

        var changed = s.WithAlert(AlertSlot.Asr, before: false, AlertMode.Silent).WithAlert(AlertSlot.Maghrib, before: true, AlertMode.Off);
        var plan = Plan(Afternoon, changed);
        Assert.Equal(("Asr in 20 minutes", false), (plan[0].Title, plan[0].Silent));
        Assert.Equal(("It's time for Asr", true), (plan[1].Title, plan[1].Silent));
        Assert.Equal("It's time for Maghrib", plan[2].Title); // its reminder is off
        Assert.Equal("Isha in 20 minutes", plan[3].Title);
    }

    [Fact]
    public void Before_reminders_can_be_turned_off_together()
    {
        Assert.All(Plan(Afternoon, new WidgetSettings(AlertMinutes: 0)), a => Assert.StartsWith("It's time for", a.Title));
        Assert.Equal(new DateTime(2027, 1, 15, 14, 48, 0), Plan(Afternoon, new WidgetSettings(AlertMinutes: 10))[0].LocalTime);
        var allOff = new WidgetSettings(AlertMinutes: 0);
        foreach (var slot in Enum.GetValues<AlertSlot>()) allOff = allOff.WithAlert(slot, before: false, AlertMode.Off);
        Assert.Empty(Plan(Afternoon, allOff));
    }

    [Fact]
    public void Last_third_of_the_night_can_be_alerted()
    {
        var s = new WidgetSettings().WithAlert(AlertSlot.LastThird, before: true, AlertMode.On).WithAlert(AlertSlot.LastThird, before: false, AlertMode.Silent);
        var thirds = Plan(Afternoon, s).Where(a => a.Title.Contains("ast third")).ToList();
        Assert.Equal("Last third in 20 minutes", thirds[0].Title);
        Assert.Equal(new DateTime(2027, 1, 16, 1, 27, 0), thirds[0].LocalTime);
        Assert.Equal("The last third of the night has begun", thirds[1].Title);
        Assert.Equal(new DateTime(2027, 1, 16, 1, 47, 0), thirds[1].LocalTime);
        Assert.Equal("1:47 AM · Cairo, Egypt", thirds[1].Body);
        Assert.True(thirds[1].Silent);

        // Just after midnight, tonight's last third is still ahead.
        var early = Plan(new DateTime(2027, 1, 15, 0, 30, 0), s).First(a => a.Title.StartsWith("The last third"));
        Assert.Equal((new DateOnly(2027, 1, 15), 1), (DateOnly.FromDateTime(early.LocalTime), early.LocalTime.Hour));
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
        var third = Plan(Afternoon, s.WithAlert(AlertSlot.LastThird, before: false, AlertMode.On)).First(a => a.Title.Contains("الثلث"));
        Assert.Equal("بدأ الثلث الأخير من الليل", third.Title);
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
        var xml = XDocument.Parse(AlertPlanner.ToastXml(new PrayerAlert("x", Afternoon, DateTimeOffset.Now, "Asr <soon> & \"now\"", "2:58 PM", Silent: false)));
        Assert.Equal("ms-widgetboard:", xml.Root!.Attribute("launch")!.Value);
        Assert.Equal("protocol", xml.Root.Attribute("activationType")!.Value);
        var texts = xml.Descendants("text").Select(t => t.Value).ToArray();
        Assert.Equal(["Asr <soon> & \"now\"", "2:58 PM"], texts);
        Assert.Null(xml.Root.Element("audio")); // the user's own notification sound
    }

    [Fact]
    public void Silent_notifications_make_no_sound()
    {
        var xml = XDocument.Parse(AlertPlanner.ToastXml(new PrayerAlert("x", Afternoon, DateTimeOffset.Now, "Asr", "2:58 PM", Silent: true)));
        Assert.Equal("true", xml.Root!.Element("audio")!.Attribute("silent")!.Value);
    }

    [Theory]
    [InlineData("10", 10)]
    [InlineData("0", 0)]
    [InlineData("7", 20)] // not one of the choices: keep the current value
    public void Lead_time_is_saved(string minutes, int expected) =>
        Assert.Equal(expected, CustomizeForm.Parse($$"""{"alertMinutes":"{{minutes}}"}""", new WidgetSettings()).AlertMinutes);

    [Fact]
    public void Per_prayer_choices_are_saved()
    {
        var s = CustomizeForm.ParseNotifications("""{"before_0":"Silent","at_2":"Off","at_5":"On","before_3":"Loud","at_9":"On"}""", new WidgetSettings());
        Assert.Equal(AlertMode.Silent, s.AlertFor(AlertSlot.Fajr, before: true));
        Assert.Equal(AlertMode.Off, s.AlertFor(AlertSlot.Asr, before: false));
        Assert.Equal(AlertMode.On, s.AlertFor(AlertSlot.LastThird, before: false));
        Assert.Equal(AlertMode.On, s.AlertFor(AlertSlot.Maghrib, before: true)); // unknown value: unchanged
        Assert.Equal(AlertMode.On, s.AlertFor(AlertSlot.Dhuhr, before: false));
    }

    [Fact]
    public void Notifications_page_lists_each_prayer_and_the_last_third()
    {
        var s = new WidgetSettings().WithAlert(AlertSlot.Asr, before: false, AlertMode.Silent);
        var d = JsonDocument.Parse(CustomizeForm.BuildData(s)).RootElement;
        var rows = d.GetProperty("alertRows").EnumerateArray().ToArray();
        Assert.Equal(["Fajr", "Dhuhr", "Asr", "Maghrib", "Isha", "Last third"], rows.Select(r => r.GetProperty("name").GetString()!).ToArray());
        Assert.Equal(("before_2", "at_2"), (rows[2].GetProperty("beforeId").GetString(), rows[2].GetProperty("atId").GetString()));
        Assert.Equal(("On", "Silent"), (rows[2].GetProperty("before").GetString(), rows[2].GetProperty("at").GetString()));
        Assert.Equal(("Off", "Off"), (rows[5].GetProperty("before").GetString(), rows[5].GetProperty("at").GetString()));
        Assert.Equal(["On", "Silent", "Off"], rows[0].GetProperty("choices").EnumerateArray().Select(c => c.GetProperty("title").GetString()!).ToArray());

        var ar = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(Language: UiLanguage.Arabic))).RootElement;
        var arRow = ar.GetProperty("alertRows")[0];
        Assert.Equal("الفجر", arRow.GetProperty("name").GetString());
        Assert.Equal(["تشغيل", "صامت", "إيقاف"], arRow.GetProperty("choices").EnumerateArray().Select(c => c.GetProperty("title").GetString()!).ToArray());

        var t = CustomizeForm.Template(CustomizePage.Notifications);
        Assert.Contains("\"id\": \"${beforeId}\"", t);
        Assert.Contains("\"id\": \"${atId}\"", t);
        Assert.Contains("\"verb\": \"saveNotifications\"", t);
        Assert.Contains("\"verb\": \"openSettings\"", t);
        Assert.DoesNotContain("$root", t);
    }

    [Fact]
    public void Notifications_page_says_when_Windows_has_notifications_turned_off()
    {
        var on = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings())).RootElement;
        Assert.False(on.GetProperty("notificationsOff").GetBoolean());
        var off = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(), notificationsOff: true)).RootElement;
        Assert.True(off.GetProperty("notificationsOff").GetBoolean());
        Assert.Equal("Notifications are off in Windows.", off.GetProperty("t").GetProperty("notificationsOff").GetString());
        var ar = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(Language: UiLanguage.Arabic), notificationsOff: true)).RootElement;
        Assert.Equal("فتح الإعدادات", ar.GetProperty("t").GetProperty("openNotificationSettings").GetString());

        var t = CustomizeForm.Template(CustomizePage.Notifications);
        Assert.Contains("\"$when\": \"${notificationsOff}\"", t);
        Assert.Contains("\"verb\": \"openNotificationSettings\"", t);
    }

    [Fact]
    public void Settings_page_offers_the_lead_time_and_a_way_to_the_notifications_page()
    {
        var d = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings())).RootElement;
        Assert.Equal("20", d.GetProperty("alertMinutes").GetString());
        Assert.Equal(["0", "5", "10", "15", "20", "30"], d.GetProperty("alertChoices").EnumerateArray().Select(c => c.GetProperty("value").GetString()!).ToArray());
        Assert.Equal("Off", d.GetProperty("alertChoices")[0].GetProperty("title").GetString());
        Assert.Equal("20 minutes", d.GetProperty("alertChoices")[4].GetProperty("title").GetString());
        var ar = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(Language: UiLanguage.Arabic))).RootElement;
        Assert.Equal("١٥ دقيقة", ar.GetProperty("alertChoices")[3].GetProperty("title").GetString());

        var t = CustomizeForm.Template(CustomizePage.Settings);
        Assert.Contains("\"id\": \"alertMinutes\"", t);
        Assert.Contains("\"verb\": \"openNotifications\"", t);
    }

    [Fact]
    public void Moving_between_settings_and_notifications()
    {
        var s = new WidgetSettings();
        // Settings -> Notifications keeps what was chosen on the Settings page.
        var (s1, st1, saved1) = CustomizeForm.Apply(s, new(CustomizePage.Settings), "openNotifications", """{"use24h":"true","alertMinutes":"10"}""");
        Assert.Equal((true, 10, CustomizePage.Notifications, true), (s1.Use24h, s1.AlertMinutes, st1.Page, saved1));
        // Save goes back to Settings.
        var (s2, st2, saved2) = CustomizeForm.Apply(s1, st1, "saveNotifications", """{"at_1":"Off"}""");
        Assert.Equal((AlertMode.Off, CustomizePage.Settings, true), (s2.AlertFor(AlertSlot.Dhuhr, before: false), st2.Page, saved2));
        // Back does not save.
        var (_, st3, saved3) = CustomizeForm.Apply(s2, new(CustomizePage.Notifications), "openSettings", """{"at_1":"On"}""");
        Assert.Equal((CustomizePage.Settings, false), (st3.Page, saved3));
    }

    public static TheoryData<AlertSlot, bool, AlertMode> EveryChoice()
    {
        var data = new TheoryData<AlertSlot, bool, AlertMode>();
        foreach (var slot in Enum.GetValues<AlertSlot>())
            foreach (var before in new[] { true, false })
                foreach (var mode in Enum.GetValues<AlertMode>()) data.Add(slot, before, mode);
        return data;
    }

    /// <summary>Each prayer's reminder and at-time alert follow their own choice and no other.</summary>
    [Theory]
    [MemberData(nameof(EveryChoice))]
    public void Every_prayer_follows_its_own_choice(AlertSlot slot, bool before, AlertMode mode)
    {
        // Everything else off, so only the one choice under test can produce notifications.
        var s = new WidgetSettings();
        foreach (var other in Enum.GetValues<AlertSlot>()) s = s.WithAlert(other, true, AlertMode.Off).WithAlert(other, false, AlertMode.Off);
        s = s.WithAlert(slot, before, mode);

        var plan = Plan(Afternoon, s);
        string name = slot == AlertSlot.LastThird ? "Last third" : slot.ToString();
        if (mode == AlertMode.Off) { Assert.Empty(plan); return; }

        // One a day for the days ahead; today's may already have passed (Fajr and Dhuhr have at 1:45 PM).
        Assert.InRange(plan.Count, AlertPlanner.DaysAhead - 1, AlertPlanner.DaysAhead);
        Assert.Equal(plan.Count, plan.Select(a => a.LocalTime.AddMinutes(before ? 20 : 0).AddHours(-12).Date).Distinct().Count());
        Assert.All(plan, a =>
        {
            Assert.Equal(mode == AlertMode.Silent, a.Silent);
            if (before) Assert.Equal($"{name} in 20 minutes", a.Title);
            else Assert.Equal(slot == AlertSlot.LastThird ? "The last third of the night has begun" : $"It's time for {name}", a.Title);
        });
        // The time in the text is the prayer's own time; the reminder comes 20 minutes before it.
        foreach (var a in plan)
        {
            var prayerTime = before ? a.LocalTime.AddMinutes(20) : a.LocalTime;
            Assert.StartsWith(Texts.English.Time(prayerTime, false) + " · ", a.Body);
        }
    }
}
