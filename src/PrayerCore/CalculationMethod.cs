namespace PrayerCore;

public enum Method { Auto, Egyptian, UmmAlQura, MuslimWorldLeague, Isna, Dubai, Karachi, Kuwait, Qatar, Singapore, Turkey }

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
        _ => throw new ArgumentOutOfRangeException(nameof(m), "Resolve Auto with ForTimeZone first"),
    };

    /// <summary>The method used by the local authority of the region the time zone belongs to.</summary>
    public static Method ForTimeZone(TimeZoneInfo tz)
    {
        string id = tz.Id;
        if (!id.Contains('/') && TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var iana)) id = iana;
        return id switch
        {
            "Africa/Cairo" => Method.Egyptian,
            "Asia/Riyadh" or "Asia/Aden" => Method.UmmAlQura,
            "Asia/Dubai" or "Asia/Muscat" => Method.Dubai,
            "Asia/Kuwait" => Method.Kuwait,
            "Asia/Qatar" or "Asia/Bahrain" => Method.Qatar,
            "Asia/Karachi" or "Asia/Kolkata" or "Asia/Calcutta" or "Asia/Dhaka" or "Asia/Kabul" => Method.Karachi,
            "Asia/Singapore" or "Asia/Jakarta" or "Asia/Pontianak" or "Asia/Makassar" or "Asia/Jayapura"
                or "Asia/Kuala_Lumpur" or "Asia/Kuching" or "Asia/Brunei" => Method.Singapore,
            "Europe/Istanbul" => Method.Turkey,
            _ when id.StartsWith("America/") => Method.Isna,
            _ => Method.MuslimWorldLeague,
        };
    }

    public static Method Resolve(Method m, TimeZoneInfo tz) => m == Method.Auto ? ForTimeZone(tz) : m;

    public static string DisplayName(Method m) => m switch
    {
        Method.Auto => "Automatic (by location)",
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
