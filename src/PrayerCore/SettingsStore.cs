using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrayerCore;

/// <summary>Persists widget settings and the last known location as JSON files in a folder.</summary>
public class SettingsStore(string folder)
{
    static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    string SettingsPath => Path.Combine(folder, "settings.json");
    string LocationPath => Path.Combine(folder, "location.json");

    public WidgetSettings Load() => Read<WidgetSettings>(SettingsPath) ?? new WidgetSettings();
    public void Save(WidgetSettings s) => Write(SettingsPath, s);
    public LocationFix? LoadCachedFix() => Read<LocationFix>(LocationPath);
    public void SaveCachedFix(LocationFix fix) => Write(LocationPath, fix);

    static T? Read<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null;
        }
        catch (Exception e) when (e is JsonException or IOException or NotSupportedException)
        {
            return null;
        }
    }

    void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(folder);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Json));
        File.Move(tmp, path, overwrite: true);
    }
}
