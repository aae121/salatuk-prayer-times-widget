using System.Globalization;
using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>The Store trial: full use for 7 days, then a card asking to buy.</summary>
public class LicenceTests
{
    static readonly DateTimeOffset Now = new(2027, 1, 15, 13, 45, 0, TimeSpan.FromHours(2));
    static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
    static readonly LocationFix CairoFix = new(30.0444, 31.2357, "Cairo, Egypt");

    [Fact]
    public void A_copy_without_a_Store_licence_is_treated_as_bought() =>
        Assert.Equal(LicenceKind.Full, Licence.From(hasStoreLicence: false, isActive: false, isTrial: false, Now, Now).Kind);

    [Fact]
    public void A_bought_copy_is_full() =>
        Assert.Equal(LicenceKind.Full, Licence.From(true, isActive: true, isTrial: false, DateTimeOffset.MaxValue, Now).Kind);

    [Theory]
    [InlineData(6.9, 7)]
    [InlineData(4.2, 5)]
    [InlineData(1.0, 1)]
    [InlineData(0.01, 1)] // the last hours still count as a day left
    public void A_trial_counts_the_days_left(double daysLeft, int shown)
    {
        var l = Licence.From(true, isActive: true, isTrial: true, Now.AddDays(daysLeft), Now);
        Assert.Equal((LicenceKind.Trial, shown), (l.Kind, l.DaysLeft));
    }

    [Fact]
    public void A_trial_ends_when_Windows_says_so_or_its_time_is_up()
    {
        Assert.Equal(LicenceKind.Ended, Licence.From(true, isActive: false, isTrial: true, Now.AddDays(-1), Now).Kind);
        Assert.Equal(LicenceKind.Ended, Licence.From(true, isActive: true, isTrial: true, Now.AddMinutes(-1), Now).Kind);
        Assert.Equal(LicenceKind.Ended, Licence.From(true, isActive: false, isTrial: false, Now, Now).Kind); // e.g. refunded
    }

    [Theory]
    [InlineData(7, "Free trial · 7 days left", "نسخة تجريبية · باقي ٧ أيام")]
    [InlineData(2, "Free trial · 2 days left", "نسخة تجريبية · باقي يومان")]
    [InlineData(1, "Free trial · 1 day left", "نسخة تجريبية · باقي يوم واحد")]
    [InlineData(14, "Free trial · 14 days left", "نسخة تجريبية · باقي ١٤ يومًا")]
    public void Trial_wording(int days, string english, string arabic)
    {
        Assert.Equal(english, Texts.English.TrialLeft(days));
        Assert.Equal(arabic, Texts.Arabic.TrialLeft(days));
    }

    static JsonElement Card(WidgetSize size, LicenceState? licence) =>
        JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 15, 13, 45, 0), CairoFix, Cairo, new WidgetSettings(), size, CultureInfo.InvariantCulture, licence: licence)).RootElement;

    [Fact]
    public void Medium_and_large_show_the_trial_line_only_during_the_trial()
    {
        var trial = Card(WidgetSize.Medium, new LicenceState(LicenceKind.Trial, 5)).GetProperty("trial");
        Assert.True(trial.GetProperty("show").GetBoolean());
        Assert.Equal("Free trial · 5 days left", trial.GetProperty("text").GetString());
        Assert.False(Card(WidgetSize.Large, LicenceState.Full).GetProperty("trial").GetProperty("show").GetBoolean());
        Assert.False(Card(WidgetSize.Large, null).GetProperty("trial").GetProperty("show").GetBoolean());

        foreach (var size in new[] { WidgetSize.Medium, WidgetSize.Large })
        {
            var t = CardTemplates.Get(size, true);
            Assert.Contains("\"$when\": \"${trial.show}\"", t);
            Assert.Contains("\"verb\": \"buy\"", t);
        }
    }

    [Fact]
    public void Trial_ended_card_asks_to_buy()
    {
        var d = JsonDocument.Parse(CardData.BuildTrialEnded(new WidgetSettings(), CultureInfo.InvariantCulture)).RootElement;
        Assert.Equal("Your free trial has ended", d.GetProperty("title").GetString());
        Assert.Equal("Buy Salatuk to keep your prayer times and notifications.", d.GetProperty("message").GetString());
        Assert.Equal("Buy", d.GetProperty("t").GetProperty("buy").GetString());
        var ar = JsonDocument.Parse(CardData.BuildTrialEnded(new WidgetSettings(Language: UiLanguage.Arabic))).RootElement;
        Assert.Equal("انتهت الفترة التجريبية", ar.GetProperty("title").GetString());
        Assert.Equal("شراء", ar.GetProperty("t").GetProperty("buy").GetString());

        var t = CardTemplates.TrialEnded();
        Assert.Contains("\"verb\": \"buy\"", t);
        Assert.Contains("${title}", t);
        Assert.Contains("\"rtl\": true", CardTemplates.TrialEnded(rtl: true));
    }
}
