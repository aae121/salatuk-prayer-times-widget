using System.Globalization;
using System.Text.Json;

namespace PrayerCore;

/// <summary>The settings pages shown inside the card; each is short enough for a medium widget.</summary>
public enum CustomizePage { Settings, Location, Results, Notifications }

/// <summary>Which settings page a widget shows (null = the prayer card) and the last city search.</summary>
public record FormState(CustomizePage? Page = null, string? Query = null);

/// <summary>The widget's settings pages: templates, data, navigation, and parsing of the submitted inputs.</summary>
public static class CustomizeForm
{
    public const int MaxResults = 4; // what fits a medium card

    public static string Template(CustomizePage page, bool rtl = false) => CardTemplates.Directed(CardTemplates.Load($"Customize{page}"), rtl);

    /// <summary>
    /// Handles a button on a settings page: returns the settings (changed only when Saved), the page to show next,
    /// and whether the settings must be written. Back, Cancel and unknown actions never save.
    /// </summary>
    public static (WidgetSettings Settings, FormState State, bool Saved) Apply(WidgetSettings s, FormState state, string verb, string? data)
    {
        data ??= "{}";
        switch (verb)
        {
            case "openSettings":
                return (s, new(CustomizePage.Settings), false);
            case "openLocation":
                // From the Settings page the method/Asr/clock choices are kept; from elsewhere there is nothing to save.
                return state.Page == CustomizePage.Settings
                    ? (Parse(data, s), new(CustomizePage.Location), true)
                    : (s, new(CustomizePage.Location, state.Query), false);
            case "openNotifications":
                // From the Settings page its choices are kept on the way, as for the location.
                return state.Page == CustomizePage.Settings
                    ? (Parse(data, s), new(CustomizePage.Notifications), true)
                    : (s, new(CustomizePage.Notifications), false);
            case "saveNotifications":
                return (ParseNotifications(data, s), new(CustomizePage.Settings), true);
            case "saveSettings":
                return (Parse(data, s), new(), true);
            case "cancelCustomize":
                return (s, new(), false);
            case "searchCity":
                var query = Field(data, "query")?.Trim();
                return string.IsNullOrEmpty(query)
                    ? (s, new(CustomizePage.Location, state.Query), false)
                    : (s, new(CustomizePage.Results, query), false);
            case "pickCity":
                if (int.TryParse(Field(data, "city"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && CityFinder.Get(id) is { } city)
                    return (s with { ManualLat = city.Lat, ManualLon = city.Lon, ManualName = city.DisplayName, ManualTimeZoneId = ValidZone(city.TimeZone) }, new(), true);
                return (s, state, false);
            case "useDevice":
                return (s with { ManualLat = null, ManualLon = null, ManualName = null, ManualTimeZoneId = null }, new(), true);
            default:
                return (s, state, false);
        }
    }

    /// <summary>Card data for the settings pages; pass the search text to list matching cities.</summary>
    /// <param name="windows">The Windows display language, used when the language setting is Automatic.</param>
    /// <param name="notificationsOff">Windows has notifications turned off for the app: the page says so.</param>
    public static string BuildData(WidgetSettings s, string? query = null, CultureInfo? windows = null, bool notificationsOff = false)
    {
        var tx = Texts.For(s.Language, windows);
        var results = query is null ? [] : CityFinder.Search(query, MaxResults);
        return JsonSerializer.Serialize(new
        {
            t = tx.Labels(),
            method = s.Method.ToString(),
            asr = s.Asr.ToString(),
            use24h = s.Use24h ? "true" : "false",
            methods = Enum.GetValues<Method>().Select(m => new { title = CalculationMethods.DisplayName(m, tx.Language), value = m.ToString() }).ToArray(),
            location = s.ManualLat is not null && s.ManualLon is not null ? "city" : "device",
            locations = LocationChoices(s, tx),
            alertMinutes = s.AlertMinutes.ToString(CultureInfo.InvariantCulture),
            alertRows = AlertRows(s, tx),
            notificationsOff,
            alertChoices = AlertPlanner.LeadChoices.Select(n => new { title = n == 0 ? tx["alertOff"] : tx.Minutes(n), value = n.ToString(CultureInfo.InvariantCulture) }).ToArray(),
            colour = s.Colour.ToString(),
            colours = Enum.GetValues<CardColour>().Select(c => new { title = tx[$"colour{c}"], value = c.ToString() }).ToArray(),
            language = s.Language.ToString(),
            languages = new[]
            {
                new { title = tx["languageAuto"], value = nameof(UiLanguage.Auto) },
                new { title = "English", value = nameof(UiLanguage.English) },
                new { title = "العربية", value = nameof(UiLanguage.Arabic) },
            },
            currentPlace = s.ManualLat is double lat && s.ManualLon is double lon
                ? string.Format(tx["setTo"], PlaceName(s, lat, lon, tx))
                : tx["followingDevice"],
            query = query ?? "",
            noMatch = string.Format(tx["noMatch"], query ?? ""),
            hasResults = results.Count > 0,
            results = results.Select(c => new
            {
                id = c.Id.ToString(CultureInfo.InvariantCulture),
                name = c.DisplayNameIn(tx.Language),
                detail = $"{c.TimeZone.Replace('_', ' ')} · {tx.People(c.Population)}",
            }).ToArray(),
        });
    }

    static object[] LocationChoices(WidgetSettings s, Texts tx)
    {
        var device = new { title = tx["locationDevice"], value = "device" };
        if (s.ManualLat is not double lat || s.ManualLon is not double lon) return [device];
        return [device, new { title = PlaceName(s, lat, lon, tx), value = "city" }];
    }

    // The chosen city's name: as saved in English, recomputed from its position in Arabic.
    static string PlaceName(WidgetSettings s, double lat, double lon, Texts tx) =>
        tx.Rtl || string.IsNullOrWhiteSpace(s.ManualName) ? LocationResolver.NameFor(lat, lon, tx.Language) : s.ManualName!;

    static string? Field(string json, string name)
    {
        try
        {
            var root = JsonDocument.Parse(json).RootElement;
            return root.ValueKind == JsonValueKind.Object ? Str(root, name) : null;
        }
        catch (JsonException) { return null; }
    }
    /// <summary>One row per prayer and the last third, each carrying its own input ids and choices (no $root on the host).</summary>
    static object[] AlertRows(WidgetSettings s, Texts tx)
    {
        string[] names = [tx.Prayers[0], tx.Prayers[2], tx.Prayers[3], tx.Prayers[4], tx.Prayers[5], tx.LastThird];
        var choices = new[] { (AlertMode.On, "alertOn"), (AlertMode.Silent, "alertSilent"), (AlertMode.Off, "alertOff") }
            .Select(c => new { title = tx[c.Item2], value = c.Item1.ToString() }).ToArray();
        return Enum.GetValues<AlertSlot>().Select(slot => (object)new
        {
            name = names[(int)slot],
            beforeId = $"before_{(int)slot}",
            atId = $"at_{(int)slot}",
            before = s.AlertFor(slot, before: true).ToString(),
            at = s.AlertFor(slot, before: false).ToString(),
            choices,
        }).ToArray();
    }

    /// <summary>Reads the Notifications page: before_N and at_N are On, Silent or Off for <see cref="AlertSlot"/> N.</summary>
    public static WidgetSettings ParseNotifications(string json, WidgetSettings current)
    {
        JsonElement root;
        try { root = JsonDocument.Parse(json).RootElement; }
        catch (JsonException) { return current; }
        if (root.ValueKind != JsonValueKind.Object) return current;

        var s = current;
        foreach (var slot in Enum.GetValues<AlertSlot>())
        {
            if (Str(root, $"before_{(int)slot}") is { } b && Enum.TryParse<AlertMode>(b, out var bm) && Enum.IsDefined(bm)) s = s.WithAlert(slot, before: true, bm);
            if (Str(root, $"at_{(int)slot}") is { } a && Enum.TryParse<AlertMode>(a, out var am) && Enum.IsDefined(am)) s = s.WithAlert(slot, before: false, am);
        }
        return s;
    }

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
        if (Str(root, "language") is { } l && Enum.TryParse<UiLanguage>(l, out var language) && Enum.IsDefined(language)) s = s with { Language = language };
        if (Str(root, "alertMinutes") is { } am && int.TryParse(am, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes) && AlertPlanner.LeadChoices.Contains(minutes)) s = s with { AlertMinutes = minutes };
        if (Str(root, "colour") is { } col && Enum.TryParse<CardColour>(col, out var colour) && Enum.IsDefined(colour) && !int.TryParse(col, out _)) s = s with { Colour = colour };
        if (Str(root, "location") == "device") s = s with { ManualLat = null, ManualLon = null, ManualName = null, ManualTimeZoneId = null };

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
