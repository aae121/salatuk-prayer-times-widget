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
cards["location"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Location)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s)).RootElement };
cards["results"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Results)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s, "alex")).RootElement };
cards["noresults"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Results)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(s, "zzqxv")).RootElement };
var ar = s with { Language = UiLanguage.Arabic };
foreach (var size in new[] { WidgetSize.Small, WidgetSize.Medium, WidgetSize.Large })
    cards["ar-" + size.ToString().ToLowerInvariant()] = new { template = JsonDocument.Parse(CardTemplates.Get(size, true, rtl: true)).RootElement, data = JsonDocument.Parse(CardData.Build(now, fix, tz, ar, size)).RootElement };
cards["ar-settings"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Settings, rtl: true)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(ar)).RootElement };
cards["ar-results"] = new { template = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Results, rtl: true)).RootElement, data = JsonDocument.Parse(CustomizeForm.BuildData(ar, "القاهرة")).RootElement };
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "cards.js"), "window.CARDS = " + JsonSerializer.Serialize(cards) + ";");
Console.WriteLine("Wrote " + Path.GetFullPath(Path.Combine(outDir, "cards.js")));
