// Writes card templates + sample data (Cairo, 15 Jan 2027 13:45) as a JS file for preview/preview.html.
using System.Text.Json;
using PrayerCore;

var outDir = args.Length > 0 ? args[0] : "preview";
var tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
var fix = new LocationFix(30.0444, 31.2357, "Cairo, Egypt");
var now = new DateTime(2027, 1, 15, 13, 45, 0);
var s = new WidgetSettings();

var cards = new Dictionary<string, object>();
foreach (var size in Enum.GetValues<WidgetSize>())
    cards[size.ToString().ToLowerInvariant()] = new { template = JsonDocument.Parse(CardTemplates.Get(size, true)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, s, size)).RootElement };
cards["nolocation"] = new { template = JsonDocument.Parse(CardTemplates.Get(WidgetSize.Medium, false)).RootElement, data = JsonDocument.Parse(CardData.BuildNoLocation()).RootElement };
cards["settings"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Settings)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s)).RootElement };
cards["notifications"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Notifications)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s.WithAlert(AlertSlot.Isha, before: false, AlertMode.Silent).WithAlert(AlertSlot.LastThird, before: false, AlertMode.On))).RootElement };
cards["notifications-off"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Notifications)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s, notificationsOff: true)).RootElement };
cards["location"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Location)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s)).RootElement };
cards["results"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Results)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s, "alex")).RootElement };
cards["noresults"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Results)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s, "zzqxv")).RootElement };
var ar = s with { Language = UiLanguage.Arabic };
foreach (var size in new[] { WidgetSize.Small, WidgetSize.Medium, WidgetSize.Large })
    cards["ar-" + size.ToString().ToLowerInvariant()] = new { template = JsonDocument.Parse(CardTemplates.Get(size, true, rtl: true)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, ar, size)).RootElement };
cards["ar-settings"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Settings, rtl: true)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(ar)).RootElement };
cards["ar-notifications"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Notifications, rtl: true)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(ar)).RootElement };
cards["ar-results"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Results, rtl: true)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(ar, "القاهرة")).RootElement };
// Medium cards in other Windows accent colours, and with the Neutral colour setting (for the README).
foreach (var (key, light, dark) in new[] { ("green", "#0F7B0F", "#6CCB5F"), ("orange", "#BC4B09", "#FF9F5A"), ("purple", "#6B47B8", "#C5A8FF"), ("rose", "#B8245C", "#FF8DB4") })
    cards["accent-" + key] = new { template = JsonDocument.Parse(CardTemplates.Get(WidgetSize.Medium, true)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, s, WidgetSize.Medium, null, new AccentColors(Rgb.Parse(light), Rgb.Parse(dark)))).RootElement, accent = new { light, dark } };
cards["accent-neutral"] = new { template = JsonDocument.Parse(CardTemplates.Get(WidgetSize.Medium, true, colour: CardColour.Neutral)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, s with { Colour = CardColour.Neutral }, WidgetSize.Medium)).RootElement };
// The Store trial: the days-left line, and the card once it has ended.
cards["trial-medium"] = new { template = JsonDocument.Parse(CardTemplates.Get(WidgetSize.Medium, true)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, s, WidgetSize.Medium, licence: new LicenceState(LicenceKind.Trial, 5))).RootElement };
cards["trial-large"] = new { template = JsonDocument.Parse(CardTemplates.Get(WidgetSize.Large, true)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, s, WidgetSize.Large, licence: new LicenceState(LicenceKind.Trial, 1))).RootElement };
cards["trial-ended"] = new { template = JsonDocument.Parse(CardTemplates.TrialEnded()).RootElement, data = JsonDocument.Parse(CardData.BuildTrialEnded(s)).RootElement };
cards["ar-trial-ended"] = new { template = JsonDocument.Parse(CardTemplates.TrialEnded(rtl: true)).RootElement, data = JsonDocument.Parse(CardData.BuildTrialEnded(ar)).RootElement };
// The colour choices: text and drawings in the board's green, amber and red.
foreach (var c in new[] { CardColour.Green, CardColour.Amber, CardColour.Red })
    cards["colour-" + c.ToString().ToLowerInvariant()] = new { template = JsonDocument.Parse(CardTemplates.Get(WidgetSize.Medium, true, colour: c)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, s with { Colour = c }, WidgetSize.Medium)).RootElement };
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "cards.js"), "window.CARDS = " + JsonSerializer.Serialize(cards) + ";");
// Sample data for the redesign mockups (preview/redesign.html): real card data in both languages, plus how far
// the current prayer period has gone (Dhuhr to Asr at 13:45).
var redesign = new Dictionary<string, object>();
foreach (var lang in new[] { UiLanguage.English, UiLanguage.Arabic })
    foreach (var size in Enum.GetValues<WidgetSize>())
        redesign[$"{lang}-{size}".ToLowerInvariant()] = JsonDocument.Parse(CardData.Build(now, fix, tz, s with { Language = lang }, size)).RootElement;
var day = PrayerCalculator.Compute(DateOnly.FromDateTime(now), fix.Lat, fix.Lon, tz, s.Method, s.Asr);
double progress = (now - day.Dhuhr) / (day.Asr - day.Dhuhr);
File.WriteAllText(Path.Combine(outDir, "redesign-data.js"), "window.REDESIGN = " + JsonSerializer.Serialize(new { progress, cards = redesign }) + ";");
Console.WriteLine("Wrote " + Path.GetFullPath(Path.Combine(outDir, "cards.js")));
