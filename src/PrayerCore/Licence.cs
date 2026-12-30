namespace PrayerCore;

public enum LicenceKind { Full, Trial, Ended }

/// <param name="DaysLeft">During the trial: whole days left, counting a part day as one.</param>
public sealed record LicenceState(LicenceKind Kind, int DaysLeft = 0)
{
    public static readonly LicenceState Full = new(LicenceKind.Full);
}

/// <summary>
/// Turns the Microsoft Store licence into what the widget shows. The trial length and price are set in
/// Partner Center; Windows reports whether the licence is active, whether it is a trial, and when it ends.
/// </summary>
public static class Licence
{
    /// <param name="hasStoreLicence">False for a copy not installed from the Store (a developer or sideloaded build): treated as bought.</param>
    public static LicenceState From(bool hasStoreLicence, bool isActive, bool isTrial, DateTimeOffset expires, DateTimeOffset now)
    {
        if (!hasStoreLicence) return LicenceState.Full;
        if (isActive && !isTrial) return LicenceState.Full;
        if (isActive && isTrial && expires > now)
            return new(LicenceKind.Trial, Math.Max(1, (int)Math.Ceiling((expires - now).TotalDays)));
        return new(LicenceKind.Ended);
    }
}
