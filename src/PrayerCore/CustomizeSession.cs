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

    /// <summary>How soon after the dialog's new connection the host shows the widget in it.</summary>
    public static readonly TimeSpan DialogShowWindow = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Customize on a widget already at Large changes no size: the host opens a new connection to the provider,
    /// hides the widget and shows it in the dialog within a second. A Large widget shown that soon after a new
    /// connection is in the dialog.
    /// </summary>
    public static bool OpensOnShow(DateTime? hostConnectedAt, DateTime now, WidgetSize pinned, WidgetSize? sessionFrom) =>
        pinned == WidgetSize.Large && sessionFrom is null &&
        hostConnectedAt is DateTime t && now >= t && now - t <= DialogShowWindow;

    /// <summary>The Large dialog closes by hiding the widget; smaller sizes' dialogs end when the size changes back.</summary>
    public static bool EndsOnHide(WidgetSize? sessionFrom) => sessionFrom == WidgetSize.Large;

    /// <summary>
    /// What the widget shows once the dialog has closed. The host closes it as soon as a button in it is pressed,
    /// so a page reached from it (Location, search results) stays to be finished on the widget; closing it on the
    /// first page without doing anything goes back to the prayers.
    /// </summary>
    public static FormState AfterDialog(FormState form) => form.Page == CustomizePage.Settings ? new() : form;
}
