namespace PrayerCore;

public static class RefreshPolicy
{
    public static readonly TimeSpan LocationMaxAge = TimeSpan.FromMinutes(30);

    /// <summary>Look the location up again only while a widget is on screen and the last fix is stale.</summary>
    public static bool LocationRefreshDue(bool anyWidgetActive, DateTime lastFix, DateTime now) =>
        anyWidgetActive && now - lastFix > LocationMaxAge;
}
