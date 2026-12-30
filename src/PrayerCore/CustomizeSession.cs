namespace PrayerCore;

public enum SessionChange { None, Started, Ended }

public readonly record struct SessionResult(WidgetSize Pinned, WidgetSize? SessionFrom, SessionChange Change);

/// <summary>
/// The Widgets host's own "Customize widget" menu item does not call OnCustomizationRequested here. Instead it
/// hides the pinned widget and shows it at Large in a dialog, then changes it back when the dialog closes.
/// This tracks that so the dialog can show the settings.
/// </summary>
public static class CustomizeSession
{
    /// <param name="pinned">The size the widget has on the board.</param>
    /// <param name="sessionFrom">The pinned size when a customize dialog is open, else null.</param>
    /// <param name="to">The new size the host reports.</param>
    /// <param name="shownOnBoard">The host's active flag with the change: false while the dialog hides the widget.</param>
    public static SessionResult OnSizeChanged(WidgetSize pinned, WidgetSize? sessionFrom, WidgetSize to, bool shownOnBoard)
    {
        if (sessionFrom is WidgetSize from)
            return to == WidgetSize.Large ? new(pinned, from, SessionChange.None) : new(to, null, SessionChange.Ended);
        if (to == WidgetSize.Large && pinned != WidgetSize.Large && !shownOnBoard)
            return new(pinned, pinned, SessionChange.Started);
        return new(to, null, SessionChange.None);
    }
}
