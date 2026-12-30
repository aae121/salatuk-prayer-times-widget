using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using PrayerCore;

namespace PrayerCore.Tests;

public class LanguageTests
{
    static readonly CultureInfo WindowsArabic = new("ar-EG"), WindowsEnglish = new("en-US"), WindowsFrench = new("fr-FR");
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static readonly LocationFix CairoFix = new(30.0444, 31.2357, "Cairo, Egypt");
    static readonly DateTime Afternoon = new(2027, 1, 15, 13, 45, 0); // Friday 7 Shaban 1448; Asr 2:58 PM

    static JsonElement Card(WidgetSettings s, CultureInfo? windows = null, WidgetSize size = WidgetSize.Large) =>
        JsonDocument.Parse(CardData.Build(Afternoon, CairoFix, Cairo, s, size, windows)).RootElement;

    [Theory]
    [InlineData(UiLanguage.Auto, "ar-EG", UiLanguage.Arabic)]
    [InlineData(UiLanguage.Auto, "ar-SA", UiLanguage.Arabic)]
    [InlineData(UiLanguage.Auto, "en-US", UiLanguage.English)]
    [InlineData(UiLanguage.Auto, "fr-FR", UiLanguage.English)]   // not translated yet: English
    [InlineData(UiLanguage.English, "ar-EG", UiLanguage.English)]
    [InlineData(UiLanguage.Arabic, "en-US", UiLanguage.Arabic)]
    public void Automatic_follows_the_Windows_display_language(UiLanguage chosen, string windows, UiLanguage expected) =>
        Assert.Equal(expected, Texts.Resolve(chosen, new CultureInfo(windows)));

    [Fact]
    public void Language_starts_on_automatic() => Assert.Equal(UiLanguage.Auto, new WidgetSettings().Language);

    [Fact]
    public void Arabic_card_reads_in_Arabic()
    {
        var d = Card(new WidgetSettings(Language: UiLanguage.Arabic));
        Assert.Equal(["الفجر", "الشروق", "الظهر", "العصر", "المغرب", "العشاء"],
            d.GetProperty("prayers").EnumerateArray().Select(p => p.GetProperty("name").GetString()).ToArray());
        Assert.Equal(["منتصف الليل", "الثلث الأخير"], d.GetProperty("night").EnumerateArray().Select(p => p.GetProperty("name").GetString()).ToArray());
        var next = d.GetProperty("next");
        Assert.Equal(("العصر", "٢:٥٨ م", "بعد ١ س ١٣ د"), (next.GetProperty("name").GetString(), next.GetProperty("time").GetString(), next.GetProperty("countdown").GetString()));
        Assert.Equal("الجمعة، ١٥ يناير ٢٠٢٧", d.GetProperty("gregorian").GetString());
        Assert.Equal("٧ شعبان ١٤٤٨ هـ", d.GetProperty("hijri").GetString());
        Assert.Equal("القاهرة، مصر", d.GetProperty("city").GetString());
        Assert.StartsWith("تلقائي · ", d.GetProperty("method").GetString());
        Assert.True(d.GetProperty("t").GetProperty("rtl").GetBoolean());
        Assert.Equal("الصلاة القادمة", d.GetProperty("t").GetProperty("nextPrayer").GetString());
    }

    [Fact]
    public void Arabic_24_hour_times_use_Arabic_digits()
    {
        var d = Card(new WidgetSettings(Use24h: true, Language: UiLanguage.Arabic));
        Assert.Equal("١٤:٥٨", d.GetProperty("next").GetProperty("time").GetString());
    }

    [Fact]
    public void Automatic_with_Windows_in_Arabic_gives_the_Arabic_card() =>
        Assert.Equal("العصر", Card(new WidgetSettings(), WindowsArabic).GetProperty("next").GetProperty("name").GetString());

    [Fact]
    public void English_card_is_unchanged_and_left_to_right()
    {
        var d = Card(new WidgetSettings(), WindowsEnglish);
        Assert.Equal(("Asr", "2:58 PM", "in 1h 13m"), (d.GetProperty("next").GetProperty("name").GetString(), d.GetProperty("next").GetProperty("time").GetString(), d.GetProperty("next").GetProperty("countdown").GetString()));
        Assert.Equal("Friday, 15 January 2027", d.GetProperty("gregorian").GetString());
        Assert.Equal("Cairo, Egypt", d.GetProperty("city").GetString());
        Assert.False(d.GetProperty("t").GetProperty("rtl").GetBoolean());
    }

    [Fact]
    public void Windows_in_an_untranslated_language_gets_English() =>
        Assert.Equal("Asr", Card(new WidgetSettings(), WindowsFrench).GetProperty("next").GetProperty("name").GetString());

    // Every word a person sees comes from the data, so it can be in their language.
    [Theory]
    [InlineData("Small")] [InlineData("Medium")] [InlineData("Large")] [InlineData("NoLocation")]
    [InlineData("CustomizeSettings")] [InlineData("CustomizeLocation")] [InlineData("CustomizeResults")]
    public void Templates_have_no_fixed_English_words(string name)
    {
        var json = name switch
        {
            "Small" => CardTemplates.Get(WidgetSize.Small, true),
            "Medium" => CardTemplates.Get(WidgetSize.Medium, true),
            "Large" => CardTemplates.Get(WidgetSize.Large, true),
            "NoLocation" => CardTemplates.Get(WidgetSize.Medium, false),
            _ => CustomizeForm.Template(Enum.Parse<CustomizePage>(name["Customize".Length..])),
        };
        var fixedWords = Strings(JsonDocument.Parse(json).RootElement)
            .Select(s => Regex.Replace(s, @"\$\{[^}]*\}", ""))
            .Where(s => s.Any(char.IsLetter)).ToList();
        Assert.Empty(fixedWords);
    }

    // The provider flips a plain flag rather than binding it, so no host can receive the text "true" for it.
    [Fact]
    public void Templates_turn_right_to_left_for_Arabic()
    {
        var pairs = new (string Ltr, string Rtl)[]
        {
            (CardTemplates.Get(WidgetSize.Small, true), CardTemplates.Get(WidgetSize.Small, true, rtl: true)),
            (CardTemplates.Get(WidgetSize.Medium, true), CardTemplates.Get(WidgetSize.Medium, true, rtl: true)),
            (CardTemplates.Get(WidgetSize.Large, true), CardTemplates.Get(WidgetSize.Large, true, rtl: true)),
            (CardTemplates.Get(WidgetSize.Medium, false), CardTemplates.Get(WidgetSize.Medium, false, rtl: true)),
            (CustomizeForm.Template(CustomizePage.Settings), CustomizeForm.Template(CustomizePage.Settings, rtl: true)),
            (CustomizeForm.Template(CustomizePage.Location), CustomizeForm.Template(CustomizePage.Location, rtl: true)),
            (CustomizeForm.Template(CustomizePage.Results), CustomizeForm.Template(CustomizePage.Results, rtl: true)),
        };
        foreach (var (ltr, rtl) in pairs)
        {
            Assert.Single(Regex.Matches(ltr, "\"rtl\": false"));
            Assert.Single(Regex.Matches(rtl, "\"rtl\": true"));
            Assert.DoesNotContain("\"rtl\": false", rtl);
        }
    }

    [Fact]
    public void Settings_page_offers_the_language_with_automatic_first()
    {
        var d = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(), null, WindowsEnglish)).RootElement;
        Assert.Equal("Auto", d.GetProperty("language").GetString());
        var choices = d.GetProperty("languages").EnumerateArray().ToArray();
        Assert.Equal(["Auto", "English", "Arabic"], choices.Select(c => c.GetProperty("value").GetString()).ToArray());
        Assert.Equal("العربية", choices[2].GetProperty("title").GetString()); // each language in its own name
        Assert.Contains("language", CustomizeForm.Template(CustomizePage.Settings));
    }

    [Theory]
    [InlineData("Arabic", UiLanguage.Arabic)]
    [InlineData("English", UiLanguage.English)]
    [InlineData("Auto", UiLanguage.Auto)]
    public void Saving_a_language_keeps_it(string value, UiLanguage expected) =>
        Assert.Equal(expected, CustomizeForm.Parse($$"""{"language":"{{value}}"}""", new WidgetSettings(Language: UiLanguage.English)).Language);

    [Fact]
    public void Arabic_settings_pages_read_in_Arabic()
    {
        var s = new WidgetSettings(Language: UiLanguage.Arabic);
        var d = JsonDocument.Parse(CustomizeForm.BuildData(s, "cairo")).RootElement;
        Assert.Equal("الإعدادات", d.GetProperty("t").GetProperty("settings").GetString());
        Assert.Equal("حفظ", d.GetProperty("t").GetProperty("save").GetString());
        Assert.Equal("الهيئة المصرية العامة للمساحة", d.GetProperty("methods").EnumerateArray().First(m => m.GetProperty("value").GetString() == "Egyptian").GetProperty("title").GetString());
        Assert.Equal("القاهرة، مصر", d.GetProperty("results")[0].GetProperty("name").GetString());
        Assert.True(d.GetProperty("t").GetProperty("rtl").GetBoolean());
    }

    [Fact]
    public void No_location_card_follows_the_language()
    {
        var d = JsonDocument.Parse(CardData.BuildNoLocation(new WidgetSettings(), WindowsArabic)).RootElement;
        Assert.Contains("الموقع", d.GetProperty("message").GetString());
        Assert.True(d.GetProperty("t").GetProperty("rtl").GetBoolean());
    }

    [Theory]
    [InlineData(30.0444, 31.2357, "القاهرة، مصر")]
    [InlineData(31.2001, 29.9187, "الإسكندرية، مصر")]
    [InlineData(21.4225, 39.8262, "مكة، السعودية")]
    [InlineData(24.7136, 46.6753, "الرياض، السعودية")]
    [InlineData(51.5074, -0.1278, "لندن، المملكة المتحدة")]
    public void City_names_in_Arabic(double lat, double lon, string expected) =>
        Assert.Equal(expected, CityFinder.Name(lat, lon, UiLanguage.Arabic));

    [Fact]
    public void Search_results_name_the_city_in_Arabic() =>
        Assert.Equal("دبي، الإمارات", CityFinder.Search("dubai")[0].DisplayNameIn(UiLanguage.Arabic));
    [Fact]
    public void Nearby_place_in_Arabic_says_near() =>
        Assert.StartsWith("بالقرب من ", CityFinder.Name(25.45, 13.92, UiLanguage.Arabic)); // Murzuk, Libya is 30-100 km away

    static IEnumerable<string> Strings(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject())
            {
                if (p.Name is "text" or "title" or "label" or "placeholder" or "tooltip" or "altText" && p.Value.ValueKind == JsonValueKind.String)
                    yield return p.Value.GetString()!;
                foreach (var s in Strings(p.Value)) yield return s;
            }
        else if (e.ValueKind == JsonValueKind.Array)
            foreach (var i in e.EnumerateArray())
                foreach (var s in Strings(i)) yield return s;
    }
}
