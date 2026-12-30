using System.Globalization;
using System.Text;

namespace PrayerCore;

/// <summary>The widget's language. Auto follows the Windows display language (English when it is not translated).</summary>
public enum UiLanguage { Auto, English, Arabic }

/// <summary>Every word, date, time and number the widget shows, in one language.</summary>
public sealed class Texts
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly UmAlQuraCalendar Hijri = new();

    public UiLanguage Language { get; }
    public bool Rtl => Language == UiLanguage.Arabic;
    readonly Dictionary<string, string> _labels;

    /// <summary>Fajr, Sunrise, Dhuhr, Asr, Maghrib, Isha.</summary>
    public string[] Prayers { get; }
    public string Midnight => _labels["midnight"];
    public string LastThird => _labels["lastThird"];
    readonly string[] _weekdays, _months, _hijriMonths;

    Texts(UiLanguage language, string[] prayers, string[] weekdays, string[] months, string[] hijriMonths, Dictionary<string, string> labels)
    {
        (Language, Prayers, _weekdays, _months, _hijriMonths, _labels) = (language, prayers, weekdays, months, hijriMonths, labels);
    }

    public string this[string key] => _labels[key];

    /// <summary>The words the templates bind to as ${t.key}, plus the reading direction.</summary>
    public Dictionary<string, object> Labels()
    {
        var d = _labels.ToDictionary(kv => kv.Key, kv => (object)kv.Value);
        d["rtl"] = Rtl;
        return d;
    }

    public static UiLanguage Resolve(UiLanguage chosen, CultureInfo? windows) =>
        chosen != UiLanguage.Auto ? chosen
        : windows?.TwoLetterISOLanguageName == "ar" ? UiLanguage.Arabic
        : UiLanguage.English;

    public static Texts For(UiLanguage chosen, CultureInfo? windows) =>
        Resolve(chosen, windows) == UiLanguage.Arabic ? Arabic : English;

    /// <summary>Western digits become Arabic-Indic digits in Arabic (and the decimal point the Arabic one).</summary>
    public string Digits(string s)
    {
        if (!Rtl) return s;
        var sb = new StringBuilder(s.Length);
        foreach (char c in s) sb.Append(c is >= '0' and <= '9' ? (char)('٠' + (c - '0')) : c);
        return sb.ToString();
    }

    public string Time(DateTime t, bool use24h) => Rtl
        ? Digits(use24h ? t.ToString("HH:mm", Inv) : $"{t.ToString("h:mm", Inv)} {(t.Hour < 12 ? "ص" : "م")}")
        : t.ToString(use24h ? "HH:mm" : "h:mm tt", Inv);

    /// <summary>"Free trial · 5 days left"; Arabic counts days as يوم واحد, يومان, ٣–١٠ أيام, then يومًا.</summary>
    public string TrialLeft(int days) => Rtl
        ? "نسخة تجريبية · باقي " + days switch { 1 => "يوم واحد", 2 => "يومان", >= 3 and <= 10 => Digits($"{days} أيام"), _ => Digits($"{days} يومًا") }
        : $"Free trial · {days} {(days == 1 ? "day" : "days")} left";

    /// <summary>"20 minutes", "٢٠ دقيقة" (Arabic uses the plural دقائق for 3 to 10).</summary>
    public string Minutes(int n) => Rtl
        ? Digits($"{n} {(n is >= 3 and <= 10 ? "دقائق" : "دقيقة")}")
        : n == 1 ? "1 minute" : $"{n} minutes";

    /// <summary>Notification title shortly before a prayer: "Asr in 20 minutes".</summary>
    public string AlertSoon(string prayer, int minutes) => Rtl ? $"{prayer} بعد {Minutes(minutes)}" : $"{prayer} in {Minutes(minutes)}";

    /// <summary>Notification title at prayer time: "It's time for Asr".</summary>
    public string AlertNow(string prayer) => Rtl ? $"حان وقت صلاة {prayer}" : $"It's time for {prayer}";

    public string Countdown(TimeSpan remaining)
    {
        if (remaining.TotalMinutes < 1) return _labels["now"];
        int total = (int)Math.Ceiling(remaining.TotalMinutes);
        int h = total / 60, m = total % 60;
        string text = Rtl
            ? (h == 0 ? $"بعد {m} د" : m == 0 ? $"بعد {h} س" : $"بعد {h} س {m} د")
            : (h == 0 ? $"in {m}m" : m == 0 ? $"in {h}h" : $"in {h}h {m}m");
        return Digits(text);
    }

    public string Gregorian(DateTime d) => Rtl
        ? Digits($"{_weekdays[(int)d.DayOfWeek]}، {d.Day} {_months[d.Month - 1]} {d.Year}")
        : d.ToString("dddd, d MMMM yyyy", Inv);

    public string ShortDate(DateTime d) => Rtl
        ? Digits($"{_weekdays[(int)d.DayOfWeek]} {d.Day} {_months[d.Month - 1]}")
        : d.ToString("ddd d MMM", Inv);

    public string HijriDate(DateTime d)
    {
        string text = $"{Hijri.GetDayOfMonth(d)} {_hijriMonths[Hijri.GetMonth(d) - 1]} {Hijri.GetYear(d)}";
        return Rtl ? Digits(text + " هـ") : text;
    }

    public string People(long n) => Rtl
        ? Digits(n switch
        {
            >= 1_000_000 => (n / 1_000_000.0).ToString("0.#", Inv).Replace('.', '٫') + " مليون نسمة",
            >= 1_000 => (n / 1_000).ToString(Inv) + " ألف نسمة",
            _ => n.ToString(Inv) + " نسمة",
        })
        : n switch
        {
            >= 1_000_000 => (n / 1_000_000.0).ToString("0.#", Inv) + "M people",
            >= 1_000 => (n / 1_000).ToString(Inv) + "k people",
            _ => n.ToString(Inv) + " people",
        };

    public static readonly Texts English = new(UiLanguage.English,
        ["Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha"],
        [], [],
        ["Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Ula", "Jumada al-Akhirah",
         "Rajab", "Shaban", "Ramadan", "Shawwal", "Dhu al-Qadah", "Dhu al-Hijjah"],
        new()
        {
            ["midnight"] = "Midnight", ["lastThird"] = "Last third", ["tomorrowFajr"] = "Tomorrow's Fajr",
            ["nextPrayer"] = "Next prayer", ["nextShort"] = "Next", ["then"] = "Then", ["now"] = "now",
            ["automatic"] = "Automatic", ["refresh"] = "Refresh location", ["changeSettings"] = "Change settings",
            ["noLocation"] = "Turn on location to see prayer times for where you are.",
            ["openLocationSettings"] = "Open location settings", ["tryAgain"] = "Try again", ["setCity"] = "Set a city instead",
            ["settings"] = "Settings", ["save"] = "Save", ["cancel"] = "Cancel", ["back"] = "Back",
            ["location"] = "Location", ["locationDevice"] = "Automatic (this device)",
            ["findCity"] = "Find city", ["findCityTip"] = "Search for a city",
            ["calcMethod"] = "Calculation method", ["asrTime"] = "Asr time",
            ["asrStandard"] = "Standard (Shafi, Maliki, Hanbali)", ["asrHanafi"] = "Hanafi", ["hour24"] = "24-hour",
            ["language"] = "Language", ["languageAuto"] = "Automatic (Windows language)",
            ["colour"] = "Colour", ["colourAccent"] = "Windows accent", ["colourNeutral"] = "Neutral",
            ["howToTitle"] = "Salatuk", ["howToHeading"] = "Add Salatuk to your widgets",
            ["howToSteps"] = "1.  Press Win + W to open Widgets.\n2.  Select + (Add widgets).\n3.  Choose Salatuk, then pick a size.",
            ["howToNote"] = "To change the city, method or language later, open the widget's ⋯ menu and choose Customize.",
            ["openWidgets"] = "Open Widgets", ["close"] = "Close",
            ["alertBefore"] = "Notify before prayer", ["alertOff"] = "Off", ["alertAtTime"] = "At prayer time",
            ["notificationsOff"] = "Notifications are off in Windows.", ["openNotificationSettings"] = "Open settings",
            ["colourGreen"] = "Green", ["colourAmber"] = "Amber", ["colourRed"] = "Red",
            ["buy"] = "Buy", ["buyTip"] = "Open Salatuk in the Microsoft Store", ["trialEndedTitle"] = "Your free trial has ended",
            ["trialEndedBody"] = "Buy Salatuk to keep your prayer times and notifications.",
            ["lastThirdBegun"] = "The last third of the night has begun", ["alertOn"] = "On", ["alertSilent"] = "Silent",
            ["notifications"] = "Notifications", ["alertBeforeShort"] = "Before", ["alertAtShort"] = "At time",
            ["followingDevice"] = "Following this device", ["setTo"] = "Set to {0}",
            ["findACity"] = "Find a city", ["placeholder"] = "Type a city, e.g. Makkah", ["search"] = "Search",
            ["useDevice"] = "Use this device's location", ["credit"] = "City names: GeoNames, CC BY 4.0",
            ["pickCity"] = "Pick a city",
            ["noMatch"] = "No cities match \u201c{0}\u201d. Check the spelling, or try a nearby bigger city.",
            ["near"] = "Near {0}", ["cityCountry"] = "{0}, {1}",
        });

    public static readonly Texts Arabic = new(UiLanguage.Arabic,
        ["الفجر", "الشروق", "الظهر", "العصر", "المغرب", "العشاء"],
        ["الأحد", "الإثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"],
        ["يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"],
        ["محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة",
         "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة"],
        new()
        {
            ["midnight"] = "منتصف الليل", ["lastThird"] = "الثلث الأخير", ["tomorrowFajr"] = "فجر الغد",
            ["nextPrayer"] = "الصلاة القادمة", ["nextShort"] = "القادمة", ["then"] = "ثم", ["now"] = "الآن",
            ["automatic"] = "تلقائي", ["refresh"] = "تحديث الموقع", ["changeSettings"] = "تغيير الإعدادات",
            ["noLocation"] = "شغّل خدمة الموقع لعرض مواقيت الصلاة حيث أنت.",
            ["openLocationSettings"] = "فتح إعدادات الموقع", ["tryAgain"] = "إعادة المحاولة", ["setCity"] = "اختيار مدينة بدلاً من ذلك",
            ["settings"] = "الإعدادات", ["save"] = "حفظ", ["cancel"] = "إلغاء", ["back"] = "رجوع",
            ["location"] = "الموقع", ["locationDevice"] = "تلقائي (هذا الجهاز)",
            ["findCity"] = "بحث عن مدينة", ["findCityTip"] = "ابحث عن مدينة",
            ["calcMethod"] = "طريقة الحساب", ["asrTime"] = "وقت العصر",
            ["asrStandard"] = "الجمهور (الشافعي والمالكي والحنبلي)", ["asrHanafi"] = "الحنفي", ["hour24"] = "٢٤ ساعة",
            ["language"] = "اللغة", ["languageAuto"] = "تلقائي (لغة ويندوز)",
            ["colour"] = "اللون", ["colourAccent"] = "لون ويندوز", ["colourNeutral"] = "محايد",
            ["howToTitle"] = "صلاتك", ["howToHeading"] = "أضف «صلاتك» إلى الأدوات",
            ["howToSteps"] = "١.  اضغط Win + W لفتح الأدوات.\n٢.  اختر + (إضافة أدوات).\n٣.  اختر «صلاتك» ثم الحجم الذي تريده.",
            ["howToNote"] = "لتغيير المدينة أو طريقة الحساب أو اللغة لاحقاً، افتح قائمة ⋯ في الأداة واختر «تخصيص».",
            ["openWidgets"] = "فتح الأدوات", ["close"] = "إغلاق",
            ["alertBefore"] = "تنبيه قبل الصلاة", ["alertOff"] = "إيقاف", ["alertAtTime"] = "عند دخول الوقت",
            ["notificationsOff"] = "الإشعارات متوقفة في Windows.", ["openNotificationSettings"] = "فتح الإعدادات",
            ["colourGreen"] = "أخضر", ["colourAmber"] = "كهرماني", ["colourRed"] = "أحمر",
            ["buy"] = "شراء", ["buyTip"] = "فتح «صلاتك» في Microsoft Store", ["trialEndedTitle"] = "انتهت الفترة التجريبية",
            ["trialEndedBody"] = "اشترِ «صلاتك» لتستمر مواقيت الصلاة والتنبيهات.",
            ["lastThirdBegun"] = "بدأ الثلث الأخير من الليل", ["alertOn"] = "تشغيل", ["alertSilent"] = "صامت",
            ["notifications"] = "الإشعارات", ["alertBeforeShort"] = "قبل", ["alertAtShort"] = "عند الوقت",
            ["followingDevice"] = "يتبع موقع هذا الجهاز", ["setTo"] = "المدينة: {0}",
            ["findACity"] = "ابحث عن مدينة", ["placeholder"] = "اكتب اسم مدينة، مثل مكة", ["search"] = "بحث",
            ["useDevice"] = "استخدام موقع هذا الجهاز", ["credit"] = "أسماء المدن: GeoNames، CC BY 4.0",
            ["pickCity"] = "اختر مدينة",
            ["noMatch"] = "لا توجد مدينة تطابق «{0}». تحقّق من الكتابة أو جرّب مدينة أكبر قريبة.",
            ["near"] = "بالقرب من {0}", ["cityCountry"] = "{0}، {1}",
        });
}
