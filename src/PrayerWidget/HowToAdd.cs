using System.Diagnostics;
using System.Globalization;
using System.Windows.Forms;
using PrayerCore;

namespace PrayerWidget;

/// <summary>
/// Shown when the app is opened from Start (or the Store's Launch button): the widget lives on the
/// Widgets board, so this explains how to add it and offers to open the board.
/// </summary>
static class HowToAdd
{
    public static void Show()
    {
        var thread = new Thread(ShowDialog);
        thread.SetApartmentState(ApartmentState.STA); // task dialogs need a single-threaded apartment
        thread.Start();
        thread.Join();
    }

    static void ShowDialog()
    {
        Application.EnableVisualStyles();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        var tx = Texts.For(SettingsLanguage(), CultureInfo.CurrentUICulture);

        var open = new TaskDialogButton(tx["openWidgets"]);
        var close = new TaskDialogButton(tx["close"]);
        var page = new TaskDialogPage
        {
            Caption = tx["howToTitle"],
            Heading = tx["howToHeading"],
            Text = tx["howToSteps"],
            Footnote = new TaskDialogFootnote(tx["howToNote"]),
            Icon = TaskDialogIcon.Information,
            Buttons = { open, close },
            DefaultButton = open,
            RightToLeftLayout = tx.Rtl,
            AllowCancel = true,
        };
        if (TaskDialog.ShowDialog(page, TaskDialogStartupLocation.CenterScreen) == open)
        {
            try { Process.Start(new ProcessStartInfo("ms-widgetboard:") { UseShellExecute = true }); }
            catch (Exception e) { Log.Write($"Could not open the Widgets board: {e.Message}"); }
        }
    }

    // The widget's own language setting, so the window matches the widget.
    static UiLanguage SettingsLanguage()
    {
        try { return new SettingsStore(Windows.Storage.ApplicationData.Current.LocalFolder.Path).Load().Language; }
        catch { return UiLanguage.Auto; }
    }
}
