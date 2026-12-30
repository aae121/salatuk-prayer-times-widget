using PrayerCore;
using Windows.UI.ViewManagement;

namespace PrayerWidget;

/// <summary>The Windows accent colour (Settings &gt; Personalisation &gt; Colours), and a signal when it changes.</summary>
static class WindowsAccent
{
    static UISettings? _ui; // kept alive so ColorValuesChanged keeps firing

    /// <summary>The shades Windows itself uses for accent text: darker on a light board, lighter on a dark one.</summary>
    public static AccentColors? Current()
    {
        try
        {
            var ui = _ui ?? new UISettings();
            static Rgb Of(Windows.UI.Color c) => new(c.R, c.G, c.B);
            return new AccentColors(Of(ui.GetColorValue(UIColorType.AccentDark1)), Of(ui.GetColorValue(UIColorType.AccentLight2)));
        }
        catch (Exception e)
        {
            Log.Write($"Accent colour unavailable: {e.Message}");
            return null;
        }
    }

    public static void WatchChanges(Action changed)
    {
        try
        {
            _ui = new UISettings();
            _ui.ColorValuesChanged += (_, _) =>
            {
                Log.Write("Windows colours changed");
                changed();
            };
        }
        catch (Exception e) { Log.Write($"Cannot watch the accent colour: {e.Message}"); }
    }
}
