using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>Design A (Focus): the next prayer large, a bar for the time passing, and accent pieces in the Windows accent colour.</summary>
public class AccentDesignTests
{
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static readonly LocationFix CairoFix = new(30.0444, 31.2357, "Cairo, Egypt");
    static readonly AccentColors Green = new(Rgb.Parse("#0F7B0F"), Rgb.Parse("#6CCB5F"));

    static JsonElement Card(DateTime now, WidgetSettings? s = null, AccentColors? accent = null, WidgetSize size = WidgetSize.Large) =>
        JsonDocument.Parse(CardData.Build(now, CairoFix, Cairo, s ?? new WidgetSettings(), size, null, accent)).RootElement;

    [Fact]
    public void Bar_shows_how_much_of_the_time_since_the_last_prayer_has_passed()
    {
        var ui = Card(new DateTime(2027, 1, 15, 13, 45, 0)).GetProperty("ui"); // Dhuhr 12:04 -> Asr 2:58
        Assert.InRange(ui.GetProperty("progress").GetDouble(), 0.57, 0.59);
        Assert.Equal(("Dhuhr", "12:04 PM"), (ui.GetProperty("prev").GetProperty("name").GetString(), ui.GetProperty("prev").GetProperty("time").GetString()));
    }

    [Fact]
    public void After_Isha_the_bar_runs_from_Isha_to_tomorrows_Fajr()
    {
        var ui = Card(new DateTime(2027, 1, 15, 22, 0, 0)).GetProperty("ui");
        Assert.Equal("Isha", ui.GetProperty("prev").GetProperty("name").GetString());
        Assert.InRange(ui.GetProperty("progress").GetDouble(), 0.2, 0.5);
    }

    [Fact]
    public void Before_Fajr_the_bar_runs_from_last_nights_Isha()
    {
        var ui = Card(new DateTime(2027, 1, 15, 3, 0, 0)).GetProperty("ui");
        Assert.Equal("Isha", ui.GetProperty("prev").GetProperty("name").GetString());
        Assert.InRange(ui.GetProperty("progress").GetDouble(), 0.6, 0.95);
    }

    [Fact]
    public void Medium_splits_the_six_prayers_into_two_columns()
    {
        var ui = Card(new DateTime(2027, 1, 15, 13, 45, 0), size: WidgetSize.Medium).GetProperty("ui");
        Assert.Equal(["Fajr", "Sunrise", "Dhuhr"], ui.GetProperty("col1").EnumerateArray().Select(p => p.GetProperty("name").GetString()!).ToArray());
        Assert.Equal(["Asr", "Maghrib", "Isha"], ui.GetProperty("col2").EnumerateArray().Select(p => p.GetProperty("name").GetString()!).ToArray());
        Assert.True(ui.GetProperty("col2")[0].GetProperty("isNext").GetBoolean());
    }

    [Fact]
    public void Accent_pieces_follow_the_Windows_accent_colour()
    {
        var now = new DateTime(2027, 1, 15, 13, 45, 0);
        var blue = Card(now).GetProperty("ui");
        var green = Card(now, accent: Green).GetProperty("ui");
        foreach (var key in new[] { "barLight", "barDark", "pillLight", "pillDark", "nextIconLight", "nextIconDark" })
        {
            Assert.StartsWith("data:image/png;base64,", green.GetProperty(key).GetString());
            Assert.NotEqual(blue.GetProperty(key).GetString(), green.GetProperty(key).GetString());
        }
        Assert.Equal(Visuals.TintedIcon("asr", Green.Light), green.GetProperty("nextIconLight").GetString());
        Assert.Equal(Visuals.Pill(Green.Dark), green.GetProperty("pillDark").GetString());
    }

    [Fact]
    public void Neutral_uses_no_accent_colour()
    {
        var ui = Card(new DateTime(2027, 1, 15, 13, 45, 0), new WidgetSettings(UseAccent: false), Green).GetProperty("ui");
        Assert.Equal(Visuals.Pill(AccentColors.Neutral.Light), ui.GetProperty("pillLight").GetString());
        Assert.Equal(Visuals.TintedIcon("asr", AccentColors.Neutral.Dark), ui.GetProperty("nextIconDark").GetString());
        foreach (var size in Enum.GetValues<WidgetSize>())
        {
            Assert.Contains("\"color\": \"Accent\"", CardTemplates.Get(size, true));
            Assert.DoesNotContain("\"color\": \"Accent\"", CardTemplates.Get(size, true, neutral: true));
        }
    }

    [Fact]
    public void Bar_fills_from_the_start_of_the_reading_direction()
    {
        var fill = Rgb.Parse("#0F7B0F");
        var ltr = Visuals.BarPixels(0.25, fill, light: true, rtl: false);
        var rtl = Visuals.BarPixels(0.25, fill, light: true, rtl: true);
        static (byte R, byte G, byte B, byte A) Px(byte[] p, int x) { int i = (5 * Visuals.BarWidth + x) * 4; return (p[i], p[i + 1], p[i + 2], p[i + 3]); }
        Assert.Equal((fill.R, fill.G, fill.B, (byte)255), Px(ltr, 60));                       // filled near the start
        Assert.True(Px(ltr, Visuals.BarWidth - 60).A < 60);                                   // faint track near the end
        Assert.Equal((fill.R, fill.G, fill.B, (byte)255), Px(rtl, Visuals.BarWidth - 60));    // Arabic fills from the right
        Assert.True(Px(rtl, 60).A < 60);
    }

    [Fact]
    public void Tinted_icons_keep_the_shape_and_take_the_colour()
    {
        var (w, h, rgba) = Visuals.DecodePng(Convert.FromBase64String(Visuals.TintedIcon("asr", Green.Light)["data:image/png;base64,".Length..]));
        var (_, _, original) = Visuals.DecodePng(Convert.FromBase64String(Icons.DataUri("asr", false, true)["data:image/png;base64,".Length..]));
        Assert.Equal((64, 64), (w, h));
        for (int i = 0; i < rgba.Length; i += 4)
        {
            Assert.Equal(original[i + 3], rgba[i + 3]);
            if (rgba[i + 3] > 0) Assert.Equal((Green.Light.R, Green.Light.G, Green.Light.B), (rgba[i], rgba[i + 1], rgba[i + 2]));
        }
    }

    [Fact]
    public void Templates_carry_the_bar_and_the_next_prayer_hero()
    {
        foreach (var size in Enum.GetValues<WidgetSize>())
        {
            var t = CardTemplates.Get(size, true);
            Assert.Contains("${ui.barLight}", t);
            Assert.Contains("${ui.barDark}", t);
            Assert.Contains("${ui.nextIconLight}", t);
        }
        Assert.Contains("${ui.col1}", CardTemplates.Get(WidgetSize.Medium, true));
        Assert.Contains("\"url\": \"${pillLight}\"", CardTemplates.Get(WidgetSize.Large, true)); // per row: $root is unproven on the host
        Assert.DoesNotContain("$root", string.Concat(Enum.GetValues<WidgetSize>().Select(z => CardTemplates.Get(z, true))));
    }

    [Theory]
    [InlineData("Neutral", false)]
    [InlineData("Accent", true)]
    public void Colour_setting_is_saved(string value, bool useAccent) =>
        Assert.Equal(useAccent, CustomizeForm.Parse($$"""{"colour":"{{value}}"}""", new WidgetSettings(UseAccent: !useAccent)).UseAccent);

    [Fact]
    public void Settings_page_offers_the_colour_starting_on_the_Windows_accent()
    {
        Assert.True(new WidgetSettings().UseAccent);
        var d = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings())).RootElement;
        Assert.Equal("Accent", d.GetProperty("colour").GetString());
        Assert.Equal(["Accent", "Neutral"], d.GetProperty("colours").EnumerateArray().Select(c => c.GetProperty("value").GetString()!).ToArray());
        Assert.Contains("\"id\": \"colour\"", CustomizeForm.Template(CustomizePage.Settings));
    }
}
