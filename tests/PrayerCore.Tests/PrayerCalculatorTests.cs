using PrayerCore;

namespace PrayerCore.Tests;

public class PrayerCalculatorTests
{
    static readonly DateOnly RefDate = new(2027, 1, 15);

    [Theory]
    [InlineData("Africa/Cairo", 30.0444, 31.2357, Method.Egyptian, AsrMethod.Standard, "05:21", "06:52", "12:04", "14:57", "17:17", "18:39")]
    [InlineData("Africa/Cairo", 30.0444, 31.2357, Method.Egyptian, AsrMethod.Hanafi, "05:21", "06:52", "12:04", "15:40", "17:17", "18:39")]
    [InlineData("Asia/Riyadh", 21.4225, 39.8262, Method.UmmAlQura, AsrMethod.Standard, "05:41", "07:01", "12:30", "15:37", "17:59", "19:29")]
    [InlineData("Europe/London", 51.5074, -0.1278, Method.MuslimWorldLeague, AsrMethod.Standard, "05:59", "08:00", "12:10", "14:00", "16:21", "18:14")]
    [InlineData("Asia/Jakarta", -6.2088, 106.8456, Method.Singapore, AsrMethod.Standard, "04:25", "05:48", "12:02", "15:26", "18:15", "19:30")]
    [InlineData("Asia/Dubai", 25.2048, 55.2708, Method.Dubai, AsrMethod.Standard, "05:45", "07:06", "12:31", "15:29", "17:53", "19:12")]
    public void Compute_matches_reference(string tzId, double lat, double lon, Method method, AsrMethod asr,
        string fajr, string sunrise, string dhuhr, string asrT, string maghrib, string isha)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
        var d = PrayerCalculator.Compute(RefDate, lat, lon, tz, method, asr);

        AssertNear(fajr, d.Fajr, "Fajr");
        AssertNear(sunrise, d.Sunrise, "Sunrise");
        AssertNear(dhuhr, d.Dhuhr, "Dhuhr");
        AssertNear(asrT, d.Asr, "Asr");
        AssertNear(maghrib, d.Maghrib, "Maghrib");
        AssertNear(isha, d.Isha, "Isha");
    }

    [Fact]
    public void HighLatitude_summer_returns_ordered_finite_times()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");
        var date = new DateOnly(2027, 6, 21);
        var d = PrayerCalculator.Compute(date, 69.6492, 18.9553, tz, Method.MuslimWorldLeague, AsrMethod.Standard);

        Assert.True(d.Fajr < d.Sunrise, $"Fajr {d.Fajr} < Sunrise {d.Sunrise}");
        Assert.True(d.Sunrise <= d.Dhuhr);
        Assert.True(d.Dhuhr < d.Asr);
        Assert.True(d.Asr < d.Maghrib);
        Assert.True(d.Maghrib <= d.Isha, $"Maghrib {d.Maghrib} <= Isha {d.Isha}");
        Assert.True(d.Isha <= date.ToDateTime(new TimeOnly(0, 0)).AddDays(1).AddHours(3));
        Assert.Equal(date, DateOnly.FromDateTime(d.Fajr));
    }

    static void AssertNear(string expected, DateTime actual, string name)
    {
        var exp = RefDate.ToDateTime(TimeOnly.Parse(expected));
        var diff = Math.Abs((actual - exp).TotalMinutes);
        Assert.True(diff <= 2.0, $"{name}: expected {expected}, got {actual:HH:mm:ss} (diff {diff:F1} min)");
    }
}
