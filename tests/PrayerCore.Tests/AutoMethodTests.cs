using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

public class AutoMethodTests
{
    [Theory]
    [InlineData("Africa/Cairo", Method.Egyptian)]
    [InlineData("Egypt Standard Time", Method.Egyptian)]
    [InlineData("Asia/Riyadh", Method.UmmAlQura)]
    [InlineData("Asia/Dubai", Method.Dubai)]
    [InlineData("Asia/Karachi", Method.Karachi)]
    [InlineData("Asia/Jakarta", Method.Singapore)]
    [InlineData("Asia/Kuala_Lumpur", Method.Singapore)]
    [InlineData("Europe/Istanbul", Method.Turkey)]
    [InlineData("America/New_York", Method.Isna)]
    [InlineData("America/Toronto", Method.Isna)]
    [InlineData("Europe/London", Method.MuslimWorldLeague)]
    [InlineData("Africa/Lagos", Method.MuslimWorldLeague)]
    public void Auto_picks_regional_method(string tzId, Method expected) =>
        Assert.Equal(expected, CalculationMethods.ForTimeZone(TimeZoneInfo.FindSystemTimeZoneById(tzId)));

    [Fact]
    public void Default_settings_use_Auto() => Assert.Equal(Method.Auto, new WidgetSettings().Method);

    [Fact]
    public void Auto_computes_same_times_as_resolved_method()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Riyadh");
        var date = new DateOnly(2027, 1, 15);
        Assert.Equal(
            PrayerCalculator.Compute(date, 21.4225, 39.8262, tz, Method.UmmAlQura, AsrMethod.Standard),
            PrayerCalculator.Compute(date, 21.4225, 39.8262, tz, Method.Auto, AsrMethod.Standard));
    }

    [Fact]
    public void Card_shows_resolved_method_name_for_Auto()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var root = JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 15, 9, 0, 0), new LocationFix(30.0444, 31.2357, "Cairo"), tz, new WidgetSettings(), WidgetSize.Large)).RootElement;
        Assert.Equal("Automatic · Egyptian General Authority", root.GetProperty("method").GetString());
    }
}
