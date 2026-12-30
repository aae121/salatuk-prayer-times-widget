using PrayerCore;
using Windows.Services.Store;

namespace PrayerWidget;

/// <summary>
/// The Microsoft Store licence: bought, in its trial, or trial ended. Read when the widget starts, every
/// 30 minutes, and whenever Windows reports a change (such as a purchase). If it cannot be read, the widget
/// keeps working: a buyer must never be locked out by a Store hiccup.
/// </summary>
static class StoreLicence
{
    static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(30);
    static StoreContext? _context;
    static DateTime _checkedAt = DateTime.MinValue;
    static int _checking;

    public static LicenceState Current { get; private set; } = LicenceState.Full;

    /// <summary>Starts watching for licence changes; <paramref name="changed"/> runs when the state changes.</summary>
    public static void Watch(Action changed)
    {
        try
        {
            _context = StoreContext.GetDefault();
            _context.OfflineLicensesChanged += (_, _) => _ = RefreshAsync(changed, force: true);
        }
        catch (Exception e) { Log.Write($"Store licence unavailable: {e.Message}"); }
        _ = RefreshAsync(changed, force: true);
    }

    public static async Task RefreshAsync(Action changed, bool force = false)
    {
        if (_context is null || (!force && DateTime.Now - _checkedAt < CheckEvery)) return;
        if (Interlocked.Exchange(ref _checking, 1) == 1) return;
        try
        {
            var l = await _context.GetAppLicenseAsync();
            var state = Licence.From(!string.IsNullOrEmpty(l.SkuStoreId), l.IsActive, l.IsTrial, l.ExpirationDate, DateTimeOffset.Now);
            bool first = _checkedAt == DateTime.MinValue;
            _checkedAt = DateTime.Now;
            if (first || state != Current)
            {
                Log.Write($"Licence: {state.Kind}{(string.IsNullOrEmpty(l.SkuStoreId) ? " (not installed from the Store)" : "")}{(state.Kind == LicenceKind.Trial ? $", {state.DaysLeft} days left" : "")}");
                bool differs = state != Current;
                Current = state;
                if (differs) changed();
            }
        }
        catch (Exception e) { Log.Write($"Reading the Store licence failed: {e.Message}"); }
        finally { Interlocked.Exchange(ref _checking, 0); }
    }

    /// <summary>Salatuk's page in the Microsoft Store, where the trial can be bought.</summary>
    public static Uri StorePage => new($"ms-windows-store://pdp/?PFN={Windows.ApplicationModel.Package.Current.Id.FamilyName}");
}
