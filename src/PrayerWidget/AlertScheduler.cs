using PrayerCore;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace PrayerWidget;

/// <summary>
/// Hands the planned prayer notifications to Windows, which delivers them on time even when this
/// process is not running. Only reschedules when the plan changes.
/// </summary>
static class AlertScheduler
{
    static readonly object Gate = new();
    static List<PrayerAlert>? _scheduled; // what was last handed to Windows
    static readonly string AppId = Windows.ApplicationModel.Package.Current.Id.FamilyName + "!App";

    /// <summary>True when Windows has notifications turned off for this app (or for everything).</summary>
    public static bool NotificationsOff
    {
        get
        {
            try { return ToastNotificationManager.CreateToastNotifier(AppId).Setting != NotificationSetting.Enabled; }
            catch { return false; }
        }
    }

    public static void Sync(IReadOnlyList<PrayerAlert> plan)
    {
        var now = DateTimeOffset.Now;
        lock (Gate)
        {
            // Notifications that have already been shown drop out of the plan; that alone needs no rescheduling.
            if (_scheduled is not null && _scheduled.Where(a => a.DeliverAt > now).Select(a => a.Id).SequenceEqual(plan.Select(a => a.Id))) return;
            try
            {
                // The widget runs as a background COM server, which has no app id of its own: name the app.
                var notifier = ToastNotificationManager.CreateToastNotifier(AppId);
                foreach (var old in notifier.GetScheduledToastNotifications()) notifier.RemoveFromSchedule(old);
                var soonest = now.AddSeconds(5);
                int count = 0;
                foreach (var a in plan.Where(a => a.DeliverAt > soonest))
                {
                    var xml = new XmlDocument();
                    xml.LoadXml(AlertPlanner.ToastXml(a));
                    notifier.AddToSchedule(new ScheduledToastNotification(xml, a.DeliverAt)
                    {
                        Id = a.Id,
                        Tag = a.Id,
                        ExpirationTime = a.DeliverAt.AddHours(1), // gone from the notification centre once it no longer matters
                    });
                    count++;
                }
                _scheduled = plan.ToList();
                Log.Write(count == 0 ? "No notifications scheduled" : $"Scheduled {count} notifications, first: {plan[0].Title} at {plan[0].DeliverAt:yyyy-MM-dd HH:mm zzz}");
            }
            catch (Exception e) { Log.Write($"Scheduling notifications failed: {e.GetType().Name} 0x{e.HResult:X8} {e.Message}"); }
        }
    }
}
