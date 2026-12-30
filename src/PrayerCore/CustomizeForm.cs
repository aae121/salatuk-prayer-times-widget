using System.Globalization;
using System.Text.Json;

namespace PrayerCore;

/// <summary>The two settings pages shown inside the card; each is short enough for a medium widget.</summary>
public enum CustomizePage { Settings, Location }

/// <summary>The widget's settings pages: templates, data, navigation, and parsing of the submitted inputs.</summary>
public static class CustomizeForm
{
    public static string Template(CustomizePage page) => CardTemplates.Load($"Customize{page}");

    /// <summary>
    /// Where a card action leads: the page to show next (null = the prayer card) and whether the submitted
    /// inputs should be saved. Moving on to Location keeps the Settings page's choices; Back and Cancel discard.
    /// </summary>
    public static (CustomizePage? Page, bool Save) Next(CustomizePage? page, string verb) => verb switch
    {
        "openSettings" => (CustomizePage.Settings, false),
        "openLocation" => (CustomizePage.Location, true),
        "saveSettings" => (null, true),
        "cancelCustomize" => (null, false),
        _ => (page, false),
    };

    public static string BuildData(WidgetSettings s) => JsonSerializer.Serialize(new
    {
        method = s.Method.ToString(),
        asr = s.Asr.ToString(),
        use24h = s.Use24h ? "true" : "false",
        manualName = s.ManualName ?? "",
        manualLat = s.ManualLat?.ToString(CultureInfo.InvariantCulture) ?? "",
        manualLon = s.ManualLon?.ToString(CultureInfo.InvariantCulture) ?? "",
        manualTz = s.ManualTimeZoneId ?? "",
        timeZones = new[] { new { title = "Same as this PC", value = "" } }
            .Concat(TimeZoneInfo.GetSystemTimeZones().Select(z => new { title = z.DisplayName, value = z.Id })).ToArray(),
        methods = Enum.GetValues<Method>().Select(m => new { title = CalculationMethods.DisplayName(m), value = m.ToString() }).ToArray(),
    });

    /// <summary>Applies submitted Action.Execute input data to the current settings. Bad values keep the current setting.</summary>
    public static WidgetSettings Parse(string json, WidgetSettings current)
    {
        JsonElement root;
        try { root = JsonDocument.Parse(json).RootElement; }
        catch (JsonException) { return current; }
        if (root.ValueKind != JsonValueKind.Object) return current;

        var s = current;
        if (Str(root, "method") is { } m && Enum.TryParse<Method>(m, out var method) && Enum.IsDefined(method)) s = s with { Method = method };
        if (Str(root, "asr") is { } a && Enum.TryParse<AsrMethod>(a, out var asr) && Enum.IsDefined(asr)) s = s with { Asr = asr };
        if (Str(root, "use24h") is { } u && bool.TryParse(u, out var use24h)) s = s with { Use24h = use24h };

        if (root.TryGetProperty("manualLat", out _) || root.TryGetProperty("manualLon", out _))
        {
            double? lat = Num(root, "manualLat"), lon = Num(root, "manualLon");
            bool valid = lat is >= -90 and <= 90 && lon is >= -180 and <= 180;
            var name = Str(root, "manualName")?.Trim();
            s = valid
                ? s with { ManualLat = lat, ManualLon = lon, ManualName = string.IsNullOrEmpty(name) ? null : name, ManualTimeZoneId = ValidZone(Str(root, "manualTz")) }
                : s with { ManualLat = null, ManualLon = null, ManualName = null, ManualTimeZoneId = null };
        }
        return s;
    }

    static string? ValidZone(string? id) =>
        !string.IsNullOrEmpty(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out _) ? id : null;

    static string? Str(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) ? v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => v.GetRawText(),
            _ => null,
        } : null;

    static double? Num(JsonElement root, string name) =>
        Str(root, name) is { } t && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
}
