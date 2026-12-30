using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>The Widgets host cannot load ms-appx images, so icons travel in the card data as data URIs.</summary>
public class IconDataTests
{
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static JsonElement Build(DateTime now, WidgetSize size = WidgetSize.Medium) =>
        JsonDocument.Parse(CardData.Build(now, new LocationFix(30.0444, 31.2357, "Cairo"), Cairo, new WidgetSettings(), size)).RootElement;

    [Theory]
    [InlineData("fajr")] [InlineData("sunrise")] [InlineData("dhuhr")] [InlineData("asr")]
    [InlineData("maghrib")] [InlineData("isha")] [InlineData("midnight")] [InlineData("lastthird")] [InlineData("refresh")]
    public void Every_icon_has_four_distinct_png_variants(string icon)
    {
        var variants = new[] { Icons.DataUri(icon, false, true), Icons.DataUri(icon, false, false), Icons.DataUri(icon, true, true), Icons.DataUri(icon, true, false) };
        Assert.All(variants, v => Assert.StartsWith("data:image/png;base64,iVBORw0KGgo", v));
        Assert.Equal(4, variants.Distinct().Count());
    }

    [Fact]
    public void Rows_carry_light_and_dark_icons_with_accent_for_next()
    {
        var root = Build(new DateTime(2027, 1, 15, 13, 45, 0));
        var p = root.GetProperty("prayers");

        Assert.Equal(Visuals.TintedIcon("asr", AccentColors.Default.Light), p[3].GetProperty("iconLight").GetString());
        Assert.Equal(Visuals.TintedIcon("asr", AccentColors.Default.Dark), p[3].GetProperty("iconDark").GetString());
        Assert.Equal(Icons.DataUri("dhuhr", false, true), p[2].GetProperty("iconLight").GetString());
        Assert.Equal(Icons.DataUri("dhuhr", false, false), p[2].GetProperty("iconDark").GetString());
        Assert.Equal(Visuals.TintedIcon("asr", AccentColors.Default.Light), root.GetProperty("next").GetProperty("iconLight").GetString());
        Assert.Equal(Icons.DataUri("midnight", false, false), root.GetProperty("night")[0].GetProperty("iconDark").GetString());
    }

    [Fact]
    public void Large_carries_tomorrow_Fajr_icons()
    {
        var root = Build(new DateTime(2027, 1, 15, 13, 45, 0), WidgetSize.Large);
        Assert.Equal(Icons.DataUri("fajr", false, true), root.GetProperty("tomorrowFajrIconLight").GetString());
        Assert.Equal(Icons.DataUri("fajr", false, false), root.GetProperty("tomorrowFajrIconDark").GetString());
    }

    [Fact]
    public void Templates_do_not_reference_package_images()
    {
        foreach (var size in Enum.GetValues<WidgetSize>())
            Assert.DoesNotContain("ms-appx", CardTemplates.Get(size, true));
    }
}
