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
    public static Method ForTimeZone(TimeZoneInfo tz) => ForLocation(tz, null, null);

    /// <summary>
    /// The regional method for a time zone, using the coordinates to tell apart countries that share one
    /// Windows time zone (e.g. "SE Asia Standard Time" covers Thailand and Indonesia; "Arab Standard Time"
    /// covers Saudi Arabia, Kuwait, Qatar, Bahrain and Yemen).
    /// </summary>
    public static Method ForLocation(TimeZoneInfo tz, double? lat, double? lon) => ForIana(ToIana(tz.Id, lat, lon));

    static string ToIana(string id, double? lat, double? lon)
    {
        if (id.Contains('/')) return id; // already IANA (non-Windows platforms)
        if (lat is double la && lon is double lo)
        {
            bool In(double latMin, double latMax, double lonMin, double lonMax) => la >= latMin && la <= latMax && lo >= lonMin && lo <= lonMax;
            switch (id)
            {
                case "SE Asia Standard Time" when In(-11.5, 6.5, 94.5, 119.5): return "Asia/Jakarta";
                case "Arab Standard Time" when In(25.5, 26.4, 50.3, 50.85): return "Asia/Bahrain";
                case "Arab Standard Time" when In(24.4, 26.2, 50.75, 51.7): return "Asia/Qatar";
                case "Arab Standard Time" when In(28.5, 30.15, 46.5, 48.5): return "Asia/Kuwait";
                case "Arab Standard Time" when In(12.0, 17.5, 42.5, 54.0): return "Asia/Aden";
            }
        }
        return TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var iana) ? iana : id;
    }

    static Method ForIana(string id)
    {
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

    public static Method Resolve(Method m, TimeZoneInfo tz, double lat, double lon) => m == Method.Auto ? ForLocation(tz, lat, lon) : m;

    public static string DisplayName(Method m, UiLanguage language = UiLanguage.English) => language == UiLanguage.Arabic ? m switch
    {
        Method.Auto => "تلقائي (الطريقة الرسمية للمنطقة)",
        Method.Egyptian => "الهيئة المصرية العامة للمساحة",
        Method.UmmAlQura => "أم القرى (مكة)",
        Method.MuslimWorldLeague => "رابطة العالم الإسلامي",
        Method.Isna => "الجمعية الإسلامية لأمريكا الشمالية",
        Method.Dubai => "دبي",
        Method.Karachi => "جامعة العلوم الإسلامية بكراتشي",
        Method.Kuwait => "الكويت",
        Method.Qatar => "قطر",
        Method.Singapore => "سنغافورة / إندونيسيا",
        Method.Turkey => "رئاسة الشؤون الدينية (تركيا)",
        _ => m.ToString(),
    } : m switch
    {
        Method.Auto => "Automatic (official method for the area)",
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
