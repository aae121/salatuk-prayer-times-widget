using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

public class NightTimesTests
{
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static PrayerDay Day(int d) => PrayerCalculator.Compute(new DateOnly(2027, 1, d), 30.0444, 31.2357, Cairo, Method.Egyptian, AsrMethod.Standard);

    [Fact]
    public void Midnight_splits_Maghrib_to_Fajr_and_last_third_splits_Isha_to_Fajr()
    {
        var today = Day(15);
        var tomorrow = Day(16);
        var (midnight, lastThird) = PrayerCalculator.Night(today, tomorrow);

        Assert.Equal(today.Maghrib + (tomorrow.Fajr - today.Maghrib) / 2, midnight);   // 17:17 -> 05:21
        Assert.Equal(today.Isha + (tomorrow.Fajr - today.Isha) * 2 / 3, lastThird);    // 18:39 -> 05:21
        Assert.Equal(new DateTime(2027, 1, 15, 23, 19, 0), midnight);
        Assert.Equal(new DateTime(2027, 1, 16, 1, 47, 0), lastThird);
    }

    [Fact]
    public void Card_lists_night_times_after_Isha_and_never_as_next()
    {
        var fix = new LocationFix(30.0444, 31.2357, "Cairo");
        var root = JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 15, 22, 0, 0), fix, Cairo, new WidgetSettings(Use24h: true), WidgetSize.Medium)).RootElement;
        var n = root.GetProperty("night").EnumerateArray().ToList();

        Assert.Equal(2, n.Count);
        Assert.Equal("Midnight", n[0].GetProperty("name").GetString());
        Assert.Equal("midnight", n[0].GetProperty("icon").GetString());
        Assert.Equal("23:19", n[0].GetProperty("time").GetString());
        Assert.Equal("Last third", n[1].GetProperty("name").GetString());
        Assert.Equal("lastthird", n[1].GetProperty("icon").GetString());
        Assert.Equal("01:47", n[1].GetProperty("time").GetString());
        Assert.False(n[0].GetProperty("isPast").GetBoolean());
        Assert.DoesNotContain(root.GetProperty("prayers").EnumerateArray(), x => x.GetProperty("isNext").GetBoolean());
        Assert.Equal("Fajr", root.GetProperty("next").GetProperty("name").GetString());
    }

    [Fact]
    public void After_midnight_before_Fajr_shows_the_current_nights_times()
    {
        var fix = new LocationFix(30.0444, 31.2357, "Cairo");
        var root = JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 16, 0, 30, 0), fix, Cairo, new WidgetSettings(Use24h: true), WidgetSize.Medium)).RootElement;
        var n = root.GetProperty("night").EnumerateArray().ToList();

        Assert.Equal("23:19", n[0].GetProperty("time").GetString());   // last night's midnight, already past
        Assert.True(n[0].GetProperty("isPast").GetBoolean());
        Assert.Equal("01:47", n[1].GetProperty("time").GetString());   // still ahead tonight
        Assert.False(n[1].GetProperty("isPast").GetBoolean());
        Assert.Equal("Fajr", root.GetProperty("next").GetProperty("name").GetString());
    }
}
