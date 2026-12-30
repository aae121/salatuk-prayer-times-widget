using System.Globalization;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>The window shown when the app is opened from Start: how to add the widget to the board.</summary>
public class HowToAddTests
{
    static readonly string[] Keys = ["howToTitle", "howToHeading", "howToSteps", "howToNote", "openWidgets", "close"];

    [Fact]
    public void English_explains_how_to_add_the_widget()
    {
        var tx = Texts.For(UiLanguage.English, null);
        foreach (var k in Keys) Assert.False(string.IsNullOrWhiteSpace(tx[k]), k);
        Assert.Contains("Win + W", tx["howToSteps"]);
        Assert.Contains("Salatuk", tx["howToSteps"]);
        Assert.Equal("Salatuk", tx["howToTitle"]);
        Assert.Equal("Open Widgets", tx["openWidgets"]);
    }

    [Fact]
    public void Arabic_follows_the_Windows_language()
    {
        var tx = Texts.For(UiLanguage.Auto, new CultureInfo("ar-EG"));
        Assert.True(tx.Rtl);
        foreach (var k in Keys) Assert.False(string.IsNullOrWhiteSpace(tx[k]), k);
        Assert.Contains("Win + W", tx["howToSteps"]);
        Assert.Equal("فتح الأدوات", tx["openWidgets"]);
        Assert.Equal("صلاتك", tx["howToTitle"]);
        Assert.Contains("صلاتك", tx["howToSteps"]);
    }
}
