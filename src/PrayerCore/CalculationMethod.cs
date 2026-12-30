namespace PrayerCore;

public enum Method { Egyptian, UmmAlQura, MuslimWorldLeague, Isna, Dubai, Karachi, Kuwait, Qatar, Singapore, Turkey }

public enum AsrMethod { Standard, Hanafi }

/// <summary>Fajr/Isha parameters. Isha is either an angle below the horizon or a fixed delay after Maghrib.</summary>
public record MethodParams(double FajrAngle, double? IshaAngle, int? IshaMinutesAfterMaghrib, MinuteOffsets? Offsets = null);

/// <summary>Fixed minute adjustments some authorities publish on top of the astronomical times.</summary>
public record MinuteOffsets(int Sunrise, int Dhuhr, int Asr, int Maghrib);

public static class CalculationMethods
{
    public static MethodParams Get(Method m) => m switch
    {
        Method.Egyptian => new(19.5, 17.5, null),
        Method.UmmAlQura => new(18.5, null, 90),
        Method.MuslimWorldLeague => new(18, 17, null),
        Method.Isna => new(15, 15, null),
        Method.Dubai => new(18.2, 18.2, null, new MinuteOffsets(Sunrise: 0, Dhuhr: 3, Asr: 0, Maghrib: 3)),
        Method.Karachi => new(18, 18, null),
        Method.Kuwait => new(18, 17.5, null),
        Method.Qatar => new(18, null, 90),
        Method.Singapore => new(20, 18, null),
        Method.Turkey => new(18, 17, null),
        _ => throw new ArgumentOutOfRangeException(nameof(m)),
    };

    public static string DisplayName(Method m) => m switch
    {
        Method.Egyptian => "Egyptian General Authority",
        Method.UmmAlQura => "Umm al-Qura (Makkah)",
        Method.MuslimWorldLeague => "Muslim World League",
        Method.Isna => "ISNA (North America)",
        Method.Dubai => "Dubai",
        Method.Karachi => "University of Karachi",
        Method.Kuwait => "Kuwait",
        Method.Qatar => "Qatar",
        Method.Singapore => "Singapore / Indonesia",
        Method.Turkey => "Diyanet (Turkey)",
        _ => m.ToString(),
    };
}
