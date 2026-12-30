using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using PrayerCore;

namespace PrayerCore.Tests;

public class CardDataTests
{
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static readonly LocationFix CairoFix = new(30.0444, 31.2357, "Cairo, Egypt");

    static JsonElement Build(DateTime now, WidgetSettings? s = null, WidgetSize size = WidgetSize.Medium) =>
        JsonDocument.Parse(CardData.Build(now, CairoFix, Cairo, s ?? new WidgetSettings(), size)).RootElement;

    [Fact]
    public void Next_is_Asr_between_Dhuhr_and_Asr()
    {
        var root = Build(new DateTime(2027, 1, 15, 13, 45, 0));

        Assert.Equal("Asr", root.GetProperty("next").GetProperty("name").GetString());
        Assert.Matches(new Regex(@"^in 1h 1[123]m$"), root.GetProperty("next").GetProperty("countdown").GetString());
        var prayers = root.GetProperty("prayers").EnumerateArray().ToList();
        Assert.Equal(new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" }, prayers.Select(p => p.GetProperty("name").GetString()));
        Assert.Single(prayers, p => p.GetProperty("isNext").GetBoolean());
        Assert.True(prayers[3].GetProperty("isNext").GetBoolean());
        Assert.Equal("Cairo, Egypt", root.GetProperty("city").GetString());
    }

    [Fact]
    public void After_Isha_next_is_tomorrow_Fajr()
    {
        var root = Build(new DateTime(2027, 1, 15, 22, 0, 0));

        Assert.Equal("Fajr", root.GetProperty("next").GetProperty("name").GetString());
        Assert.Matches(new Regex(@"^in 7h 2\dm$"), root.GetProperty("next").GetProperty("countdown").GetString());
        // Today's list stays visible; nothing in it is "next" because the next prayer is tomorrow.
        Assert.DoesNotContain(root.GetProperty("prayers").EnumerateArray(), p => p.GetProperty("isNext").GetBoolean());
    }

    [Fact]
    public void Countdown_under_a_minute_says_now()
    {
        var d = PrayerCalculator.Compute(new DateOnly(2027, 1, 15), CairoFix.Lat, CairoFix.Lon, Cairo, Method.Egyptian, AsrMethod.Standard);
        var root = Build(d.Maghrib.AddSeconds(-30));
        Assert.Equal("Maghrib", root.GetProperty("next").GetProperty("name").GetString());
        Assert.Equal("now", root.GetProperty("next").GetProperty("countdown").GetString());
    }

    [Fact]
    public void Time_format_respects_24h()
    {
        var d = PrayerCalculator.Compute(new DateOnly(2027, 1, 15), CairoFix.Lat, CairoFix.Lon, Cairo, Method.Egyptian, AsrMethod.Standard);
        var now = new DateTime(2027, 1, 15, 9, 0, 0);

        string AsrText(bool use24h) => Build(now, new WidgetSettings(Use24h: use24h)).GetProperty("prayers")[3].GetProperty("time").GetString()!;

        Assert.Equal(d.Asr.ToString("HH:mm", CultureInfo.InvariantCulture), AsrText(true));
        Assert.Equal(d.Asr.ToString("h:mm tt", CultureInfo.InvariantCulture), AsrText(false));
        Assert.EndsWith("PM", AsrText(false));
    }

    [Fact]
    public void Hijri_date_formatted()
    {
        var root = Build(new DateTime(2027, 1, 15, 9, 0, 0));
        var cal = new UmAlQuraCalendar();
        var date = new DateTime(2027, 1, 15);

        Assert.Equal($"{cal.GetDayOfMonth(date)} Shaban {cal.GetYear(date)}", root.GetProperty("hijri").GetString());
        Assert.Equal("Friday, 15 January 2027", root.GetProperty("gregorian").GetString());
        Assert.Equal("Fri 15 Jan", root.GetProperty("shortDate").GetString());
    }

    [Fact]
    public void Large_has_tomorrowFajr_small_does_not()
    {
        var now = new DateTime(2027, 1, 15, 9, 0, 0);
        Assert.False(string.IsNullOrEmpty(Build(now, size: WidgetSize.Large).GetProperty("tomorrowFajr").GetString()));
        Assert.False(Build(now, size: WidgetSize.Small).TryGetProperty("tomorrowFajr", out _));
    }

    [Fact]
    public void Prayers_carry_icon_and_past_flag()
    {
        var root = Build(new DateTime(2027, 1, 15, 13, 45, 0));
        var prayers = root.GetProperty("prayers").EnumerateArray().ToList();

        Assert.Equal(new[] { "fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha" }, prayers.Select(p => p.GetProperty("icon").GetString()));
        Assert.Equal(new[] { true, true, true, false, false, false }, prayers.Select(p => p.GetProperty("isPast").GetBoolean()));
        Assert.Equal("asr", root.GetProperty("next").GetProperty("icon").GetString());
    }

    [Fact]
    public void After_is_the_prayer_following_next()
    {
        var root = Build(new DateTime(2027, 1, 15, 13, 45, 0));
        Assert.Equal("Maghrib", root.GetProperty("after").GetProperty("name").GetString());
    }

    [Fact]
    public void After_Isha_the_following_prayer_is_tomorrow_Dhuhr()
    {
        var root = Build(new DateTime(2027, 1, 15, 22, 0, 0));
        Assert.Equal("Dhuhr", root.GetProperty("after").GetProperty("name").GetString());
        Assert.All(root.GetProperty("prayers").EnumerateArray(), p => Assert.True(p.GetProperty("isPast").GetBoolean()));
    }

    [Fact]
    public void After_Maghrib_following_prayer_is_tomorrow_Fajr()
    {
        var d = PrayerCalculator.Compute(new DateOnly(2027, 1, 15), CairoFix.Lat, CairoFix.Lon, Cairo, Method.Egyptian, AsrMethod.Standard);
        var root = Build(d.Maghrib.AddMinutes(5));
        Assert.Equal("Isha", root.GetProperty("next").GetProperty("name").GetString());
        Assert.Equal("Fajr", root.GetProperty("after").GetProperty("name").GetString());
    }

    [Fact]
    public void NoLocation_data_has_message()
    {
        var root = JsonDocument.Parse(CardData.BuildNoLocation()).RootElement;
        Assert.Contains("location", root.GetProperty("message").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(WidgetSize.Small, true)]
    [InlineData(WidgetSize.Medium, true)]
    [InlineData(WidgetSize.Large, true)]
    [InlineData(WidgetSize.Medium, false)]
    public void All_templates_are_valid_json_with_version_1_6(WidgetSize size, bool hasLocation)
    {
        var root = JsonDocument.Parse(CardTemplates.Get(size, hasLocation)).RootElement;
        Assert.Equal("AdaptiveCard", root.GetProperty("type").GetString());
        Assert.Equal("1.6", root.GetProperty("version").GetString());
    }
}
