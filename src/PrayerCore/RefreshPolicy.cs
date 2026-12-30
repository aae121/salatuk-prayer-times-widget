namespace PrayerCore;

public static class RefreshPolicy
{
    public static readonly TimeSpan LocationMaxAge = TimeSpan.FromMinutes(30);

    /// <summary>Look the location up again only while a widget is on screen and the last fix is stale.</summary>
    public static bool LocationRefreshDue(bool anyWidgetActive, DateTime lastFix, DateTime now) =>
        anyWidgetActive && now - lastFix > LocationMaxAge;

    /// <summary>Time until half a second past the next minute, so the card changes right after prayer times.</summary>
    public static TimeSpan UntilNextMinute(DateTime now)
    {
        var nextMinute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, now.Kind).AddMinutes(1);
        return nextMinute - now + TimeSpan.FromMilliseconds(500);
    }

    public static readonly TimeSpan SettingsMaxOpen = TimeSpan.FromMinutes(5);

    /// <summary>A settings page left open this long goes back to the prayer card, so nobody is ever stuck in it.</summary>
    public static bool SettingsExpired(DateTime openedAt, DateTime now) => now - openedAt > SettingsMaxOpen;
}
