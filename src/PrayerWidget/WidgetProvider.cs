using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Windows.Widgets.Providers;
using PrayerCore;
using Windows.Storage;
using Windows.System;
using CoreSize = PrayerCore.WidgetSize;
using HostSize = Microsoft.Windows.Widgets.WidgetSize;

namespace PrayerWidget;

/// <summary>
/// Widgets Board provider. The host may create several instances of this class in one process,
/// so all state is static and guarded by <see cref="Gate"/>.
/// </summary>
[ComVisible(true)]
[ComDefaultInterface(typeof(IWidgetProvider))]
[Guid("5E4A1F0C-8D2B-4C1E-9A3F-7B6D2E8C4F10")]
public sealed class WidgetProvider : IWidgetProvider, IWidgetProvider2, IWidgetProviderAnalytics, IWidgetProviderErrors
{
    public static readonly ManualResetEvent NoWidgetsLeft = new(false);

    sealed class WidgetState(string id, HostSize size, bool active)
    {
        public string Id = id;
        public HostSize Size = size;
        public CoreSize Pinned = Map(size);  // size on the board (Size is Large while the Customize dialog shows it)
        public CoreSize? SessionFrom;        // set while the host's Customize dialog is open
        public bool Active = active;
        public FormState Form = new();   // a settings page is showing when Form.Page is set
        public DateTime FormTouched;     // last settings action, for the 5-minute way back
        public string? LastPushed;
    }

    static readonly object Gate = new();
    static readonly Dictionary<string, WidgetState> Widgets = new();
    static readonly SettingsStore Store = new(ApplicationData.Current.LocalFolder.Path);
    static readonly LocationResolver Resolver = new(new WindowsLocationSource(), Store);
    static readonly SemaphoreSlim ResolveLock = new(1, 1);
    static LocationFix? _fix;
    static DateTime _fixTime = DateTime.MinValue;
    static Timer? _timer;
    static bool _recovered;
    static DateTime? _hostConnectedAt; // a later connection than the board's own: the Customize dialog opening

    public WidgetProvider()
    {
        lock (Gate)
        {
            // The host makes one provider per connection; the first is the board, later ones are dialogs.
            if (_recovered) { _hostConnectedAt = DateTime.Now; return; }
            _recovered = true;
            _fix = Store.LoadCachedFix();
            try
            {
                foreach (var info in WidgetManager.GetDefault().GetWidgetInfos() ?? [])
                {
                    var ctx = info.WidgetContext;
                    Widgets[ctx.Id] = new WidgetState(ctx.Id, ctx.Size, ctx.IsActive);
                    Log.Write($"Recovered {ctx.Id} size={ctx.Size} active={ctx.IsActive} customState='{info.CustomState}'");
                }
            }
            catch (Exception e) { Log.Write($"Recover failed: {e.Message}"); }
            _timer = new Timer(_ => Tick(), null, RefreshPolicy.UntilNextMinute(DateTime.Now), Timeout.InfiniteTimeSpan);
            WindowsAccent.WatchChanges(PushAll);
            StoreLicence.Watch(PushAll);
        }
        _ = RefreshLocationAsync(force: true);
    }

    public void CreateWidget(WidgetContext ctx)
    {
        Log.Write($"CreateWidget {ctx.Id} def={ctx.DefinitionId} size={ctx.Size} active={ctx.IsActive}");
        lock (Gate) Widgets[ctx.Id] = new WidgetState(ctx.Id, ctx.Size, ctx.IsActive);
        NoWidgetsLeft.Reset();
        Push(ctx.Id);
        _ = RefreshLocationAsync(force: _fix is null);
    }

    public void DeleteWidget(string widgetId, string customState)
    {
        Log.Write($"DeleteWidget {widgetId}");
        lock (Gate)
        {
            Widgets.Remove(widgetId);
            if (Widgets.Count == 0)
            {
                AlertScheduler.Sync([]); // no widget left: no more notifications
                NoWidgetsLeft.Set();
            }
        }
    }

    public void OnActionInvoked(WidgetActionInvokedArgs args)
    {
        var id = args.WidgetContext.Id;
        Log.Write($"Action {args.Verb} on {id} size={args.WidgetContext.Size}");
        switch (args.Verb)
        {
            case "refresh":
                _ = RefreshLocationAsync(force: true);
                break;
            case "buy":
                _ = Launcher.LaunchUriAsync(StoreLicence.StorePage);
                break;
            case "openNotificationSettings":
                _ = Launcher.LaunchUriAsync(new Uri("ms-settings:notifications"));
                break;
            case "openLocationSettings":
                _ = Launcher.LaunchUriAsync(new Uri("ms-settings:privacy-location"));
                break;
            default:
                FormState current;
                lock (Gate) current = Widgets.TryGetValue(id, out var w) ? w.Form : new();
                var (settings, form, saved) = CustomizeForm.Apply(Store.Load(), current, args.Verb, args.Data);
                if (saved)
                {
                    try { Store.Save(settings); }
                    catch (Exception e) { Log.Write($"Save failed: {e.Message}"); }
                }
                Log.Write($"Form {current.Page?.ToString() ?? "card"} -> {form.Page?.ToString() ?? "card"} saved={saved}");
                SetForm(id, form);
                if (saved) _ = RefreshLocationAsync(force: true);
                break;
        }
    }

    public void OnWidgetContextChanged(WidgetContextChangedArgs args)
    {
        var ctx = args.WidgetContext;
        Log.Write($"ContextChanged {ctx.Id} size={ctx.Size} active={ctx.IsActive}");
        var change = SessionChange.None;
        lock (Gate)
        {
            if (Widgets.TryGetValue(ctx.Id, out var w))
            {
                // The host's "Customize widget" shows the hidden widget at Large in a dialog: show the settings there.
                var r = CustomizeSession.OnSizeChanged(w.Pinned, w.SessionFrom, Map(ctx.Size), ctx.IsActive);
                (w.Size, w.Pinned, w.SessionFrom, change) = (ctx.Size, r.Pinned, r.SessionFrom, r.Change);
                if (change == SessionChange.Started) { w.Form = new(CustomizePage.Settings); w.FormTouched = DateTime.Now; }
                else if (change == SessionChange.Ended) w.Form = CustomizeSession.AfterDialog(w.Form);
            }
        }
        if (change != SessionChange.None) Log.Write($"Customize dialog {change} for {ctx.Id}");
        Push(ctx.Id);
    }

    public void Activate(WidgetContext ctx)
    {
        Log.Write($"Activate {ctx.Id} size={ctx.Size}");
        lock (Gate)
        {
            if (!Widgets.TryGetValue(ctx.Id, out var w)) Widgets[ctx.Id] = w = new WidgetState(ctx.Id, ctx.Size, true);
            w.Active = true;
            w.Size = ctx.Size;
            // Customize on a Large widget: no size change, but a new connection and the widget shown again at once.
            if (CustomizeSession.OpensOnShow(_hostConnectedAt, DateTime.Now, w.Pinned, w.SessionFrom))
            {
                (w.SessionFrom, w.Form, w.FormTouched) = (w.Pinned, new(CustomizePage.Settings), DateTime.Now);
                Log.Write($"Customize dialog Started (Large) for {ctx.Id}");
            }
            _hostConnectedAt = null;
        }
        Push(ctx.Id);
        if (RefreshPolicy.LocationRefreshDue(true, _fixTime, DateTime.Now)) _ = RefreshLocationAsync(force: false);
    }

    public void Deactivate(string widgetId)
    {
        Log.Write($"Deactivate {widgetId}");
        lock (Gate)
        {
            if (Widgets.TryGetValue(widgetId, out var w))
            {
                w.Active = false;
                if (CustomizeSession.EndsOnHide(w.SessionFrom))
                {
                    (w.SessionFrom, w.Form) = (null, CustomizeSession.AfterDialog(w.Form));
                    w.LastPushed = null; // the card goes back when the board shows it
                    Log.Write($"Customize dialog Ended (Large) for {widgetId}");
                }
            }
        }
    }

    public void OnCustomizationRequested(WidgetCustomizationRequestedArgs args)
    {
        Log.Write($"CustomizationRequested {args.WidgetContext.Id} size={args.WidgetContext.Size} known={Widgets.ContainsKey(args.WidgetContext.Id)}");
        SetForm(args.WidgetContext.Id, new FormState(CustomizePage.Settings));
    }

    // What the host reports about our cards: errors (a card it could not show) and how people use them.
    public void OnErrorInfoReported(WidgetErrorInfoReportedArgs args) =>
        Log.Write($"Host error for {args.WidgetContext?.Id}: {args.ErrorJson}");

    public void OnAnalyticsInfoReported(WidgetAnalyticsInfoReportedArgs args) =>
        Log.Write($"Host report for {args.WidgetContext?.Id}: {args.AnalyticsJson}");

    static void SetForm(string id, FormState form)
    {
        lock (Gate)
        {
            if (Widgets.TryGetValue(id, out var w))
            {
                w.Form = form;
                w.FormTouched = DateTime.Now;
            }
        }
        Push(id);
    }

    // Runs just after each minute starts (re-armed every time, so it never drifts off the minute).
    static void Tick()
    {
        try { TickCore(); }
        catch (Exception e) { Log.Write($"Tick failed: {e.Message}"); }
        finally { _timer?.Change(RefreshPolicy.UntilNextMinute(DateTime.Now), Timeout.InfiniteTimeSpan); }
    }

    static void TickCore()
    {
        List<string> active;
        lock (Gate)
        {
            // A settings page left alone goes back to the prayer times, so nobody gets stuck in it.
            foreach (var w in Widgets.Values.Where(w => w.Form.Page is not null && RefreshPolicy.SettingsExpired(w.FormTouched, DateTime.Now)))
            {
                w.Form = new();
                if (!w.Active) w.LastPushed = null; // pushed again when shown
            }
            active = Widgets.Values.Where(w => w.Active).Select(w => w.Id).ToList();
        }
        foreach (var id in active) Push(id);
        SyncAlerts(); // adds the next day's notifications as days pass
        // Location is looked up only while a widget is on screen; the refresh pushes again when done.
        if (RefreshPolicy.LocationRefreshDue(active.Count > 0, _fixTime, DateTime.Now)) _ = RefreshLocationAsync(force: false);
        _ = StoreLicence.RefreshAsync(PushAll); // at most every 30 minutes
    }

    static async Task RefreshLocationAsync(bool force)
    {
        if (!await ResolveLock.WaitAsync(0)) return; // a refresh is already running
        try
        {
            if (force || DateTime.Now - _fixTime > RefreshPolicy.LocationMaxAge)
            {
                TimeZoneInfo.ClearCachedData(); // pick up time zone changes when travelling
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                var fix = await Resolver.ResolveAsync(Store.Load(), cts.Token);
                lock (Gate)
                {
                    _fix = fix;
                    _fixTime = DateTime.Now;
                }
            }
        }
        catch (Exception e) { Log.Write($"Refresh failed: {e.Message}"); }
        finally { ResolveLock.Release(); }
        PushAll();
    }

    static void PushAll()
    {
        List<string> ids;
        lock (Gate) ids = Widgets.Keys.ToList();
        foreach (var id in ids) Push(id);
        SyncAlerts();
    }

    /// <summary>Keeps the prayer notifications scheduled with Windows in step with the location and settings.</summary>
    static void SyncAlerts()
    {
        LocationFix? fix;
        lock (Gate)
        {
            if (Widgets.Count == 0) return;
            fix = _fix;
        }
        if (fix is null) return; // keep what was scheduled for the last known place
        if (StoreLicence.Current.Kind == LicenceKind.Ended) { AlertScheduler.Sync([]); return; } // no notifications once the trial is over
        try
        {
            var settings = Store.Load();
            var tz = LocationResolver.TimeZoneFor(settings);
            AlertScheduler.Sync(AlertPlanner.Plan(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz), fix, tz, settings, CultureInfo.CurrentUICulture));
        }
        catch (Exception e) { Log.Write($"Planning notifications failed: {e.Message}"); }
    }

    static void Push(string id)
    {
        WidgetState? w;
        LocationFix? fix;
        lock (Gate)
        {
            if (!Widgets.TryGetValue(id, out w)) return;
            fix = _fix;
        }
        try
        {
            var settings = Store.Load();
            var windows = CultureInfo.CurrentUICulture; // the Windows display language, for Language = Automatic
            bool rtl = Texts.For(settings.Language, windows).Rtl;
            string template, data;
            if (w.Form.Page is CustomizePage page)
            {
                template = CustomizeForm.Template(page, rtl);
                data = CustomizeForm.BuildData(settings, page == CustomizePage.Results ? w.Form.Query : null, windows, page == CustomizePage.Notifications && AlertScheduler.NotificationsOff);
            }
            else if (StoreLicence.Current.Kind == LicenceKind.Ended)
            {
                template = CardTemplates.TrialEnded(rtl);
                data = CardData.BuildTrialEnded(settings, windows);
            }
            else if (fix is null)
            {
                template = CardTemplates.Get(CoreSize.Medium, hasLocation: false, rtl);
                data = CardData.BuildNoLocation(settings, windows);
            }
            else
            {
                var size = Map(w.Size);
                template = CardTemplates.Get(size, hasLocation: true, rtl, settings.Colour);
                var tz = LocationResolver.TimeZoneFor(settings);
                data = CardData.Build(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz), fix, tz, settings, size, windows, WindowsAccent.Current(), StoreLicence.Current);
            }
            WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(id) { Template = template, Data = data });
            string kind = w.Form.Page is CustomizePage shown ? shown.ToString() : fix is null ? "NoLocation" : Map(w.Size).ToString();
            if (kind != w.LastPushed) { w.LastPushed = kind; Log.Write($"Pushed {kind} to {id}"); }
        }
        catch (Exception e) { Log.Write($"Update {id} failed: {e.Message}"); }
    }

    static CoreSize Map(HostSize s) => s switch
    {
        HostSize.Small => CoreSize.Small,
        HostSize.Large => CoreSize.Large,
        _ => CoreSize.Medium,
    };
}
