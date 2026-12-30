using System.Globalization;
using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>Regression tests for the whole-branch review findings.</summary>
public class ReviewFixTests
{
    // Important 1: in northern summers Isha falls after midnight; at 00:05 it is still the next prayer.
    [Fact]
    public void Isha_after_midnight_is_still_next_after_the_date_changes()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Helsinki");
        var fix = new LocationFix(60.1699, 24.9384, "Helsinki");
        var s = new WidgetSettings(Method.MuslimWorldLeague);
        var yesterday = PrayerCalculator.Compute(new DateOnly(2027, 6, 20), fix.Lat, fix.Lon, tz, s.Method, s.Asr);
        Assert.True(yesterday.Isha > new DateTime(2027, 6, 21, 0, 5, 0), $"precondition: Isha {yesterday.Isha} is after 00:05");

        var root = JsonDocument.Parse(CardData.Build(new DateTime(2027, 6, 21, 0, 5, 0), fix, tz, s, WidgetSize.Medium)).RootElement;

        Assert.Equal("Isha", root.GetProperty("next").GetProperty("name").GetString());
        Assert.Matches(@"^in \d+m$", root.GetProperty("next").GetProperty("countdown").GetString());
        var isha = root.GetProperty("prayers")[5];
        Assert.True(isha.GetProperty("isNext").GetBoolean());
        Assert.Equal(yesterday.Isha.ToString("h:mm tt", CultureInfo.InvariantCulture), isha.GetProperty("time").GetString());
        Assert.Equal("Fajr", root.GetProperty("after").GetProperty("name").GetString());
    }

    // Important 2: Windows time zone IDs are shared by several countries; coordinates pick the right one.
    [Theory]
    [InlineData("SE Asia Standard Time", -6.2088, 106.8456, Method.Singapore)]        // Jakarta
    [InlineData("SE Asia Standard Time", 13.7563, 100.5018, Method.MuslimWorldLeague)] // Bangkok
    [InlineData("Arab Standard Time", 25.2854, 51.5310, Method.Qatar)]                // Doha
    [InlineData("Arab Standard Time", 29.3759, 47.9774, Method.Kuwait)]               // Kuwait City
    [InlineData("Arab Standard Time", 26.2285, 50.5860, Method.Qatar)]                // Manama
    [InlineData("Arab Standard Time", 24.7136, 46.6753, Method.UmmAlQura)]            // Riyadh
    [InlineData("Egypt Standard Time", 30.0444, 31.2357, Method.Egyptian)]            // Cairo
    [InlineData("Arabian Standard Time", 25.2048, 55.2708, Method.Dubai)]             // Dubai
    [InlineData("Singapore Standard Time", 3.1390, 101.6869, Method.Singapore)]       // Kuala Lumpur
    [InlineData("Eastern Standard Time", 40.7128, -74.0060, Method.Isna)]             // New York
    public void Auto_uses_coordinates_to_split_shared_Windows_zones(string windowsId, double lat, double lon, Method expected) =>
        Assert.Equal(expected, CalculationMethods.ForLocation(TimeZoneInfo.FindSystemTimeZoneById(windowsId), lat, lon));

    [Fact]
    public void Auto_compute_uses_location_for_shared_zone()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        var date = new DateOnly(2027, 1, 15);
        Assert.Equal(
            PrayerCalculator.Compute(date, -6.2088, 106.8456, tz, Method.Singapore, AsrMethod.Standard),
            PrayerCalculator.Compute(date, -6.2088, 106.8456, tz, Method.Auto, AsrMethod.Standard));
    }

    // Important 3: Umm al-Qura puts Isha 120 minutes after Maghrib during Ramadan.
    [Fact]
    public void UmmAlQura_Isha_is_120_minutes_after_Maghrib_in_Ramadan()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Riyadh");
        var ramadan = DateOnly.FromDateTime(new UmAlQuraCalendar().ToDateTime(1448, 9, 15, 0, 0, 0, 0));
        var d = PrayerCalculator.Compute(ramadan, 21.4225, 39.8262, tz, Method.UmmAlQura, AsrMethod.Standard);
        Assert.Equal(TimeSpan.FromMinutes(120), d.Isha - d.Maghrib);
    }

    [Fact]
    public void UmmAlQura_Isha_is_90_minutes_after_Maghrib_outside_Ramadan()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Riyadh");
        var shawwal = DateOnly.FromDateTime(new UmAlQuraCalendar().ToDateTime(1448, 10, 15, 0, 0, 0, 0));
        var d = PrayerCalculator.Compute(shawwal, 21.4225, 39.8262, tz, Method.UmmAlQura, AsrMethod.Standard);
        Assert.Equal(TimeSpan.FromMinutes(90), d.Isha - d.Maghrib);
    }

    // Important 4: a manual city can carry its own time zone.
    [Fact]
    public void Manual_location_with_time_zone_uses_that_zone()
    {
        var s = new WidgetSettings(ManualLat: 21.4225, ManualLon: 39.8262, ManualName: "Makkah", ManualTimeZoneId: "Arab Standard Time");
        Assert.Equal("Arab Standard Time", LocationResolver.TimeZoneFor(s).Id);
    }

    [Theory]
    [InlineData(21.4225, 39.8262, null)]             // manual city, no zone chosen
    [InlineData(21.4225, 39.8262, "Not A Zone")]     // unknown zone id
    [InlineData(null, null, "Arab Standard Time")]   // zone without a manual city
    public void Otherwise_the_PC_time_zone_is_used(double? lat, double? lon, string? tzId)
    {
        var s = new WidgetSettings(ManualLat: lat, ManualLon: lon, ManualTimeZoneId: tzId);
        Assert.Equal(TimeZoneInfo.Local.Id, LocationResolver.TimeZoneFor(s).Id);
    }

    [Fact]
    public void Customize_parses_time_zone()
    {
        // The zone itself now comes from the picked city (see SettingsPagesTests); parsing still validates it.
        var s = CustomizeForm.Parse("""{"manualName":"Makkah","manualLat":"21.4225","manualLon":"39.8262","manualTz":"Arab Standard Time"}""", new WidgetSettings());
        Assert.Equal("Arab Standard Time", s.ManualTimeZoneId);

        var cleared = CustomizeForm.Parse("""{"manualLat":"","manualLon":"","manualTz":"Arab Standard Time"}""", s);
        Assert.Null(cleared.ManualTimeZoneId);

        var bad = CustomizeForm.Parse("""{"manualLat":"21.4","manualLon":"39.8","manualTz":"Nope"}""", new WidgetSettings());
        Assert.Null(bad.ManualTimeZoneId);
    }

    // The card updates just after each minute starts, so "Next" switches on time.
    [Theory]
    [InlineData(30, 250, 30250)]
    [InlineData(59, 900, 600)]
    [InlineData(0, 500, 60000)]
    public void Timer_fires_half_a_second_into_the_next_minute(int second, int ms, int expectedMs)
    {
        var now = new DateTime(2027, 1, 15, 12, 0, second, ms);
        Assert.Equal(TimeSpan.FromMilliseconds(expectedMs), RefreshPolicy.UntilNextMinute(now));
    }

    // Re-graded minor 9: no location lookups while the panel is closed.
    [Theory]
    [InlineData(true, 31, true)]
    [InlineData(true, 10, false)]
    [InlineData(false, 120, false)]
    public void Location_refresh_only_while_a_widget_is_visible(bool anyActive, int minutesSinceFix, bool expected)
    {
        var now = new DateTime(2027, 1, 15, 12, 0, 0);
        Assert.Equal(expected, RefreshPolicy.LocationRefreshDue(anyActive, now.AddMinutes(-minutesSinceFix), now));
    }
}
