using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>
/// Settings live inside the card (gear button), because this Widgets host never calls
/// OnCustomizationRequested. Two short pages so each fits a medium card.
/// </summary>
public class SettingsPagesTests
{
    [Theory]
    [InlineData(null, "openSettings", CustomizePage.Settings, false)]                // gear
    [InlineData(CustomizePage.Settings, "openLocation", CustomizePage.Location, true)] // keeps page-1 changes
    [InlineData(CustomizePage.Location, "openSettings", CustomizePage.Settings, false)] // Back discards
    [InlineData(CustomizePage.Settings, "saveSettings", null, true)]
    [InlineData(CustomizePage.Location, "saveSettings", null, true)]
    [InlineData(CustomizePage.Location, "cancelCustomize", null, false)]
    [InlineData(CustomizePage.Settings, "refresh", CustomizePage.Settings, false)]
    [InlineData(null, "refresh", null, false)]
    public void Verbs_move_between_card_and_pages(CustomizePage? from, string verb, CustomizePage? to, bool save)
    {
        var (page, shouldSave) = CustomizeForm.Next(from, verb);
        Assert.Equal(to, page);
        Assert.Equal(save, shouldSave);
    }

    [Fact]
    public void Settings_page_has_method_asr_and_clock_with_save_location_cancel()
    {
        var t = CustomizeForm.Template(CustomizePage.Settings);
        Assert.Equal(["asr", "method", "use24h"], InputIds(t));
        Assert.Equal(["cancelCustomize", "openLocation", "saveSettings"], Verbs(t));
        Assert.Equal("none", AssociatedInputs(t, "cancelCustomize"));
    }

    [Fact]
    public void Location_page_has_place_fields_with_save_and_back()
    {
        var t = CustomizeForm.Template(CustomizePage.Location);
        Assert.Equal(["manualLat", "manualLon", "manualName", "manualTz"], InputIds(t));
        Assert.Equal(["openSettings", "saveSettings"], Verbs(t));
        Assert.Equal("none", AssociatedInputs(t, "openSettings"));
        Assert.Contains("GeoNames", t);
    }

    [Theory]
    [InlineData(WidgetSize.Medium)]
    [InlineData(WidgetSize.Large)]
    public void Medium_and_large_cards_have_a_gear_that_opens_settings(WidgetSize size)
    {
        Assert.Contains("openSettings", Verbs(CardTemplates.Get(size, hasLocation: true)));

        var tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var data = JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 15, 13, 45, 0), new LocationFix(30.0444, 31.2357, "Cairo"), tz, new WidgetSettings(), size)).RootElement;
        Assert.Equal(Icons.DataUri("settings", false, true), data.GetProperty("settingsIconLight").GetString());
        Assert.Equal(Icons.DataUri("settings", false, false), data.GetProperty("settingsIconDark").GetString());
    }

    [Fact]
    public void No_location_card_offers_to_set_a_city()
    {
        var t = CardTemplates.Get(WidgetSize.Medium, hasLocation: false);
        Assert.Contains("openLocation", Verbs(t));
        Assert.DoesNotContain("Customize menu", t);
    }

    static List<string> InputIds(string template) =>
        Walk(JsonDocument.Parse(template).RootElement)
            .Where(e => e.TryGetProperty("type", out var ty) && ty.GetString()!.StartsWith("Input.") && e.TryGetProperty("id", out _))
            .Select(e => e.GetProperty("id").GetString()!).Order().ToList();

    static List<string> Verbs(string template) =>
        Walk(JsonDocument.Parse(template).RootElement)
            .Where(e => e.TryGetProperty("verb", out _))
            .Select(e => e.GetProperty("verb").GetString()!).Distinct().Order().ToList();

    static string? AssociatedInputs(string template, string verb) =>
        Walk(JsonDocument.Parse(template).RootElement)
            .First(e => e.TryGetProperty("verb", out var v) && v.GetString() == verb)
            .TryGetProperty("associatedInputs", out var a) ? a.GetString() : null;

    static IEnumerable<JsonElement> Walk(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Object)
        {
            yield return e;
            foreach (var p in e.EnumerateObject())
                foreach (var c in Walk(p.Value)) yield return c;
        }
        else if (e.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in e.EnumerateArray())
                foreach (var c in Walk(item)) yield return c;
        }
    }
}
