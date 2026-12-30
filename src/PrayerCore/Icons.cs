using System.Collections.Concurrent;

namespace PrayerCore;

/// <summary>
/// Prayer icons as PNG data URIs. The Widgets host renders cards in its own process and cannot load
/// images from this app's package (ms-appx), so icons are embedded in the card data instead.
/// </summary>
public static class Icons
{
    static readonly ConcurrentDictionary<string, string> Cache = new();

    public static string DataUri(string icon, bool accent, bool light)
    {
        string name = $"{icon}-{(accent ? "accent-" : "")}{(light ? "light" : "dark")}";
        return Cache.GetOrAdd(name, static n =>
        {
            using var s = typeof(Icons).Assembly.GetManifestResourceStream($"PrayerCore.Icons.{n}.png")
                ?? throw new InvalidOperationException($"Missing icon {n}");
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        });
    }
}
