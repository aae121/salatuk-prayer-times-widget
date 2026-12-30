using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>
/// Settings live inside the card (gear button), because this Widgets host never calls
/// OnCustomizationRequested. Two short pages so each fits a medium card.
/// </summary>
public class SettingsPagesTests
{
    static readonly WidgetSettings Start = new();
    static (WidgetSettings Settings, FormState State, bool Saved) Do(FormState state, string verb, string data = "{}", WidgetSettings? s = null) =>
        CustomizeForm.Apply(s ?? Start, state, verb, data);

    [Fact]
    public void Gear_opens_settings() =>
        Assert.Equal((CustomizePage.Settings, false), (Do(new(), "openSettings").State.Page, Do(new(), "openSettings").Saved));

    [Fact]
    public void Going_to_location_keeps_the_settings_page_choices()
    {
        var r = Do(new(CustomizePage.Settings), "openLocation", """{"method":"Egyptian","asr":"Hanafi","use24h":"true"}""");
        Assert.Equal(CustomizePage.Location, r.State.Page);
        Assert.True(r.Saved);
        Assert.Equal((Method.Egyptian, AsrMethod.Hanafi, true), (r.Settings.Method, r.Settings.Asr, r.Settings.Use24h));
    }

    [Fact]
    public void Set_a_city_from_the_no_location_card_saves_nothing()
    {
        var r = Do(new(), "openLocation");
        Assert.Equal((CustomizePage.Location, false), (r.State.Page, r.Saved));
    }

    [Fact]
    public void Searching_lists_matches()
    {
        var r = Do(new(CustomizePage.Location), "searchCity", """{"query":"  Cairo "}""");
        Assert.Equal((CustomizePage.Results, "Cairo", false), (r.State.Page, r.State.Query, r.Saved));
    }

    [Fact]
    public void Searching_for_nothing_stays_on_the_location_page() =>
        Assert.Equal(CustomizePage.Location, Do(new(CustomizePage.Location), "searchCity", """{"query":"  "}""").State.Page);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Picking_a_city_sets_place_and_time_zone_and_returns_to_the_card(bool idAsString)
    {
        var city = CityFinder.Search("cairo")[0];
        var data = idAsString ? $$"""{"city":"{{city.Id}}"}""" : $$"""{"city":{{city.Id}}}""";
        var r = Do(new(CustomizePage.Results, "cairo"), "pickCity", data);
        Assert.Null(r.State.Page);
        Assert.True(r.Saved);
        Assert.Equal((city.Lat, city.Lon, "Cairo, Egypt", "Africa/Cairo"),
            (r.Settings.ManualLat!.Value, r.Settings.ManualLon!.Value, r.Settings.ManualName, r.Settings.ManualTimeZoneId));
    }

    [Theory]
    [InlineData("""{"city":"abc"}""")]
    [InlineData("""{"city":-5}""")]
    [InlineData("{}")]
    public void A_bad_pick_changes_nothing(string data)
    {
        var r = Do(new(CustomizePage.Results, "cairo"), "pickCity", data);
        Assert.Equal((CustomizePage.Results, false), (r.State.Page, r.Saved));
    }

    [Fact]
    public void Use_this_device_clears_the_city()
    {
        var manual = new WidgetSettings(ManualLat: 21.4, ManualLon: 39.8, ManualName: "Makkah", ManualTimeZoneId: "Asia/Riyadh");
        var r = Do(new(CustomizePage.Location), "useDevice", s: manual);
        Assert.Equal((null, true), (r.State.Page, r.Saved));
        Assert.Equal((null, null, null, null), (r.Settings.ManualLat, r.Settings.ManualLon, r.Settings.ManualName, r.Settings.ManualTimeZoneId));
    }

    [Theory]
    [InlineData(CustomizePage.Results, "openLocation", CustomizePage.Location)]   // Back from the list
    [InlineData(CustomizePage.Location, "openSettings", CustomizePage.Settings)]  // Back from location
    [InlineData(CustomizePage.Settings, "cancelCustomize", null)]
    [InlineData(CustomizePage.Settings, "refresh", CustomizePage.Settings)]       // not a page action
    public void Back_cancel_and_other_actions_save_nothing(CustomizePage from, string verb, CustomizePage? to)
    {
        var r = Do(new(from, "cairo"), verb);
        Assert.Equal((to, false), (r.State.Page, r.Saved));
    }

    [Fact]
    public void Save_on_the_settings_page_applies_and_returns_to_the_card()
    {
        var r = Do(new(CustomizePage.Settings), "saveSettings", """{"method":"Karachi"}""");
        Assert.Equal((null, true, Method.Karachi), (r.State.Page, r.Saved, r.Settings.Method));
    }

    // The user picked "Automatic" and pressed Save expecting the device location back: that must work.
    [Fact]
    public void Choosing_automatic_location_on_the_settings_page_follows_the_device_again()
    {
        var manual = new WidgetSettings(ManualLat: 21.4, ManualLon: 39.8, ManualName: "Makkah, Saudi Arabia", ManualTimeZoneId: "Asia/Riyadh");
        var r = Do(new(CustomizePage.Settings), "saveSettings", """{"location":"device","method":"Auto"}""", manual);
        Assert.Equal((null, true), (r.State.Page, r.Saved));
        Assert.Equal((null, null, null, null), (r.Settings.ManualLat, r.Settings.ManualLon, r.Settings.ManualName, r.Settings.ManualTimeZoneId));
    }

    [Fact]
    public void Keeping_the_city_on_the_settings_page_keeps_it()
    {
        var manual = new WidgetSettings(ManualLat: 21.4, ManualLon: 39.8, ManualName: "Makkah, Saudi Arabia");
        var r = Do(new(CustomizePage.Settings), "saveSettings", """{"location":"city","method":"Karachi"}""", manual);
        Assert.Equal((21.4, "Makkah, Saudi Arabia", Method.Karachi), (r.Settings.ManualLat!.Value, r.Settings.ManualName, r.Settings.Method));
    }

    [Fact]
    public void Location_choices_offer_the_device_and_the_chosen_city()
    {
        var none = JsonDocument.Parse(CustomizeForm.BuildData(Start)).RootElement;
        Assert.Equal("device", none.GetProperty("location").GetString());
        Assert.Equal(["device"], none.GetProperty("locations").EnumerateArray().Select(c => c.GetProperty("value").GetString()).ToArray());

        var city = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(ManualLat: 21.4, ManualLon: 39.8, ManualName: "Makkah, Saudi Arabia"))).RootElement;
        Assert.Equal("city", city.GetProperty("location").GetString());
        var choices = city.GetProperty("locations").EnumerateArray().ToArray();
        Assert.Equal(["device", "city"], choices.Select(c => c.GetProperty("value").GetString()).ToArray());
        Assert.Equal("Makkah, Saudi Arabia", choices[1].GetProperty("title").GetString());
    }

    [Fact]
    public void Method_automatic_does_not_read_like_a_location_setting() =>
        Assert.DoesNotContain("location", CalculationMethods.DisplayName(Method.Auto), StringComparison.OrdinalIgnoreCase);
    [Fact]
    public void Settings_page_has_method_asr_and_clock_with_save_location_cancel()
    {
        var t = CustomizeForm.Template(CustomizePage.Settings);
        Assert.Equal(["alertMinutes", "asr", "colour", "language", "location", "method", "use24h"], InputIds(t));
        Assert.Equal(["cancelCustomize", "openLocation", "openNotifications", "saveSettings"], Verbs(t));
        Assert.Null(AssociatedInputs(t, "openNotifications")); // the Settings choices are kept on the way
        Assert.Equal("none", AssociatedInputs(t, "cancelCustomize"));
    }

    [Fact]
    public void Location_page_searches_by_name_and_can_return_to_the_device()
    {
        var t = CustomizeForm.Template(CustomizePage.Location);
        Assert.Equal(["query"], InputIds(t));
        Assert.Equal(["openSettings", "searchCity", "useDevice"], Verbs(t));
        Assert.Equal("none", AssociatedInputs(t, "openSettings"));
        Assert.Equal("none", AssociatedInputs(t, "useDevice"));
        Assert.Contains("${t.credit}", t); // the GeoNames credit (CC BY 4.0) shows in every language
        Assert.All(new[] { Texts.English, Texts.Arabic }, tx => Assert.Contains("GeoNames", tx["credit"]));
    }

    [Fact]
    public void Results_page_lists_cities_to_pick_with_back()
    {
        var t = CustomizeForm.Template(CustomizePage.Results);
        Assert.Equal(["openLocation", "pickCity"], Verbs(t));
        Assert.Equal("none", AssociatedInputs(t, "openLocation"));

        var d = JsonDocument.Parse(CustomizeForm.BuildData(Start, "cairo")).RootElement;
        var results = d.GetProperty("results");
        Assert.InRange(results.GetArrayLength(), 1, 4);
        Assert.Equal("Cairo, Egypt", results[0].GetProperty("name").GetString());
        Assert.Equal(CityFinder.Search("cairo")[0].Id.ToString(), results[0].GetProperty("id").GetString());
        Assert.Equal("cairo", d.GetProperty("query").GetString());
    }

    [Fact]
    public void Location_page_says_where_times_come_from()
    {
        Assert.Equal("Following this device", JsonDocument.Parse(CustomizeForm.BuildData(Start)).RootElement.GetProperty("currentPlace").GetString());
        var manual = new WidgetSettings(ManualLat: 30.06, ManualLon: 31.25, ManualName: "Cairo, Egypt");
        Assert.Equal("Set to Cairo, Egypt", JsonDocument.Parse(CustomizeForm.BuildData(manual)).RootElement.GetProperty("currentPlace").GetString());
    }

    // The host clips whatever does not fit a medium card, so the buttons must come before every input.
    [Theory]
    [InlineData(CustomizePage.Settings)]
    [InlineData(CustomizePage.Location)]
    public void Buttons_come_before_inputs_so_they_are_never_cut_off(CustomizePage page)
    {
        var order = Walk(JsonDocument.Parse(CustomizeForm.Template(page)).RootElement).ToList();
        int firstButton = order.FindIndex(e => e.TryGetProperty("verb", out _));
        int firstInput = order.FindIndex(e => e.TryGetProperty("type", out var ty) && ty.GetString()!.StartsWith("Input."));
        Assert.InRange(firstButton, 0, firstInput - 1);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(6, true)]
    public void A_forgotten_settings_page_returns_to_prayer_times_after_5_minutes(int minutesOpen, bool expired)
    {
        var now = new DateTime(2027, 1, 15, 12, 0, 0);
        Assert.Equal(expired, RefreshPolicy.SettingsExpired(now.AddMinutes(-minutesOpen), now));
    }

    [Theory]
    [InlineData(WidgetSize.Medium)]
    [InlineData(WidgetSize.Large)]
    public void Header_has_a_refresh_button_and_no_gear(WidgetSize size)
    {
        var card = JsonDocument.Parse(CardTemplates.Get(size, hasLocation: true)).RootElement;
        var refreshers = Walk(card).Where(e => e.TryGetProperty("selectAction", out var a) && a.TryGetProperty("verb", out var v) && v.GetString() == "refresh").ToList();
        Assert.NotEmpty(refreshers);
        Assert.All(refreshers, r => Assert.Contains("refreshIcon", r.GetRawText())); // only the arrow refreshes, not the city name
        Assert.DoesNotContain("settingsIcon", card.GetRawText());

        var tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var data = JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 15, 13, 45, 0), new LocationFix(30.0444, 31.2357, "Cairo"), tz, new WidgetSettings(), size)).RootElement;
        Assert.Equal(Icons.DataUri("refresh", false, true), data.GetProperty("refreshIconLight").GetString());
        Assert.Equal(Icons.DataUri("refresh", false, false), data.GetProperty("refreshIconDark").GetString());
        Assert.False(data.TryGetProperty("settingsIconLight", out _));
    }

    // Customize on a widget already pinned at Large changes no size, so the host gives no signal: the footer is the way in.
    [Fact]
    public void Large_card_method_line_opens_settings() =>
        Assert.Contains("openSettings", Verbs(CardTemplates.Get(WidgetSize.Large, hasLocation: true)));

    [Theory]
    [InlineData(WidgetSize.Medium)]
    [InlineData(WidgetSize.Large)]
    public void The_date_line_wraps_instead_of_being_cut_off(WidgetSize size)
    {
        var dateLine = Walk(JsonDocument.Parse(CardTemplates.Get(size, hasLocation: true)).RootElement)
            .First(e => e.TryGetProperty("text", out var tx) && tx.GetString()!.Contains("${hijri}"));
        Assert.True(dateLine.GetProperty("wrap").GetBoolean());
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
