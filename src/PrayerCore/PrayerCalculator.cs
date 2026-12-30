namespace PrayerCore;

/// <summary>
/// Astronomical prayer time calculation (sun declination + equation of time), following the
/// widely used praytimes.org formulation, with angle-based high-latitude adjustment.
/// </summary>
public static class PrayerCalculator
{
    const double RiseSetAngle = 0.833;
    // When the sun never rises/sets (polar day/night), sunrise/sunset are taken at this latitude.
    const double MaxRiseSetLatitude = 65.0;

    public static PrayerDay Compute(DateOnly date, double lat, double lon, TimeZoneInfo tz, Method method, AsrMethod asr)
    {
        var resolved = CalculationMethods.Resolve(method, tz, lat, lon);
        var p = CalculationMethods.Get(resolved);
        double offset = tz.GetUtcOffset(date.ToDateTime(new TimeOnly(12, 0))).TotalHours;
        double jd = JulianDate(date.Year, date.Month, date.Day) - lon / (15.0 * 24.0);
        double asrFactor = asr == AsrMethod.Hanafi ? 2 : 1;

        // Initial guesses (hours), refined once using the sun position at those times.
        double fajr = 5, sunrise = 6, dhuhr = 12, asrT = 13, sunset = 18, isha = 18;
        for (int i = 0; i < 2; i++)
        {
            fajr = SunAngleTime(jd, fajr / 24, lat, p.FajrAngle, ccw: true);
            sunrise = RiseSetTime(jd, sunrise / 24, lat, ccw: true);
            dhuhr = MidDay(jd, dhuhr / 24);
            asrT = AsrTime(jd, asrT / 24, lat, asrFactor);
            sunset = RiseSetTime(jd, sunset / 24, lat, ccw: false);
            if (p.IshaAngle is double ia) isha = SunAngleTime(jd, isha / 24, lat, ia, ccw: false);
        }

        // Convert from local solar to clock time.
        double adj = offset - lon / 15.0;
        fajr += adj; sunrise += adj; dhuhr += adj; asrT += adj; sunset += adj;
        if (p.IshaAngle is not null) isha += adj;

        // High latitudes: angle-based rule (portion of the night = angle / 60).
        double night = sunrise + 24 - sunset;
        double fajrPortion = p.FajrAngle / 60.0 * night;
        if (double.IsNaN(fajr) || sunrise - fajr > fajrPortion) fajr = sunrise - fajrPortion;

        int? ishaMinutes = p.IshaMinutesAfterMaghrib;
        if (resolved == Method.UmmAlQura && IsRamadan(date)) ishaMinutes = 120; // official Ramadan rule

        if (ishaMinutes is int mins)
        {
            isha = sunset + mins / 60.0;
        }
        else
        {
            double ishaPortion = p.IshaAngle!.Value / 60.0 * night;
            if (double.IsNaN(isha) || isha - sunset > ishaPortion) isha = sunset + ishaPortion;
        }

        if (p.Offsets is { } o)
        {
            sunrise += o.Sunrise / 60.0; dhuhr += o.Dhuhr / 60.0; asrT += o.Asr / 60.0; sunset += o.Maghrib / 60.0;
        }

        DateTime At(double h) => date.ToDateTime(TimeOnly.MinValue).AddMinutes(Math.Round(h * 60));
        return new PrayerDay(date, At(fajr), At(sunrise), At(dhuhr), At(asrT), At(sunset), At(isha));
    }

    /// <summary>
    /// Night times for the night starting on <paramref name="evening"/>: Midnight is halfway from Maghrib to the
    /// next Fajr; the last third starts two-thirds of the way from Isha to the next Fajr.
    /// </summary>
    public static (DateTime Midnight, DateTime LastThird) Night(PrayerDay evening, PrayerDay nextDay) =>
        (evening.Maghrib + (nextDay.Fajr - evening.Maghrib) / 2,
         evening.Isha + (nextDay.Fajr - evening.Isha) * 2 / 3);

    static readonly System.Globalization.UmAlQuraCalendar Hijri = new();

    static bool IsRamadan(DateOnly date)
    {
        var d = date.ToDateTime(new TimeOnly(12, 0));
        return d >= Hijri.MinSupportedDateTime && d <= Hijri.MaxSupportedDateTime && Hijri.GetMonth(d) == 9;
    }

    static double RiseSetTime(double jd, double t, double lat, bool ccw)
    {
        double r = SunAngleTime(jd, t, lat, RiseSetAngle, ccw);
        if (double.IsNaN(r))
            r = SunAngleTime(jd, t, Math.Clamp(lat, -MaxRiseSetLatitude, MaxRiseSetLatitude), RiseSetAngle, ccw);
        return r;
    }

    static double MidDay(double jd, double t) => FixHour(12 - SunPosition(jd + t).EqT);

    static double SunAngleTime(double jd, double t, double lat, double angle, bool ccw)
    {
        var (decl, _) = SunPosition(jd + t);
        double noon = MidDay(jd, t);
        double cosH = (-Sin(angle) - Sin(decl) * Sin(lat)) / (Cos(decl) * Cos(lat));
        if (cosH < -1 || cosH > 1) return double.NaN;
        double h = ArcCos(cosH) / 15.0;
        return noon + (ccw ? -h : h);
    }

    static double AsrTime(double jd, double t, double lat, double factor)
    {
        var (decl, _) = SunPosition(jd + t);
        double angle = -ArcCot(factor + Tan(Math.Abs(lat - decl)));
        return SunAngleTime(jd, t, lat, angle, ccw: false);
    }

    static (double Decl, double EqT) SunPosition(double jd)
    {
        double d = jd - 2451545.0;
        double g = FixAngle(357.529 + 0.98560028 * d);
        double q = FixAngle(280.459 + 0.98564736 * d);
        double l = FixAngle(q + 1.915 * Sin(g) + 0.020 * Sin(2 * g));
        double e = 23.439 - 0.00000036 * d;
        double ra = ArcTan2(Cos(e) * Sin(l), Cos(l)) / 15.0;
        double eqt = q / 15.0 - FixHour(ra);
        double decl = ArcSin(Sin(e) * Sin(l));
        return (decl, eqt);
    }

    static double JulianDate(int year, int month, int day)
    {
        if (month <= 2) { year -= 1; month += 12; }
        double a = Math.Floor(year / 100.0);
        double b = 2 - a + Math.Floor(a / 4);
        return Math.Floor(365.25 * (year + 4716)) + Math.Floor(30.6001 * (month + 1)) + day + b - 1524.5;
    }

    static double Rad(double d) => d * Math.PI / 180.0;
    static double Deg(double r) => r * 180.0 / Math.PI;
    static double Sin(double d) => Math.Sin(Rad(d));
    static double Cos(double d) => Math.Cos(Rad(d));
    static double Tan(double d) => Math.Tan(Rad(d));
    static double ArcSin(double x) => Deg(Math.Asin(x));
    static double ArcCos(double x) => Deg(Math.Acos(x));
    static double ArcTan2(double y, double x) => Deg(Math.Atan2(y, x));
    static double ArcCot(double x) => Deg(Math.Atan(1 / x));
    static double FixAngle(double a) => Fix(a, 360);
    static double FixHour(double h) => Fix(h, 24);
    static double Fix(double a, double b) { a -= b * Math.Floor(a / b); return a < 0 ? a + b : a; }
}
