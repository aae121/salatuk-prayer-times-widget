namespace PrayerCore;

/// <summary>One day's prayer times as local wall-clock times in the requested time zone.</summary>
public record PrayerDay(DateOnly Date, DateTime Fajr, DateTime Sunrise, DateTime Dhuhr, DateTime Asr, DateTime Maghrib, DateTime Isha);
