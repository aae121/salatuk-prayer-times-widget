using System.Text.Json;
using System.Text.RegularExpressions;
using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>
/// Every part of a card follows the Windows light/dark theme. Container styles are painted by the host's
/// own palette (its dark-mode "accent" is a light panel), so cards use the card background only.
/// </summary>
public class CardThemeTests
{
    [Theory]
    [InlineData("Small")] [InlineData("Medium")] [InlineData("Large")] [InlineData("NoLocation")] [InlineData("Settings")] [InlineData("Location")] [InlineData("Results")]
    public void Templates_paint_no_container_backgrounds(string name)
    {
        var template = name switch
        {
            "NoLocation" => CardTemplates.Get(WidgetSize.Medium, hasLocation: false),
            "Settings" => CustomizeForm.Template(CustomizePage.Settings),
            "Location" => CustomizeForm.Template(CustomizePage.Location),
            "Results" => CustomizeForm.Template(CustomizePage.Results),
            _ => CardTemplates.Get(Enum.Parse<WidgetSize>(name), hasLocation: true),
        };
        Assert.DoesNotMatch(new Regex("\"style\"\\s*:\\s*\"(accent|emphasis|good|attention|warning)\""), template);
        Assert.DoesNotContain("backgroundImage", template);
    }

    // The Widgets host ignored ${if(isNext, 'Accent', ...)}: the next prayer was not highlighted on the real widget.
    // Rows choose their look with $when (which the host handles, as the light/dark icons prove) and fixed values.
    [Theory]
    [InlineData(WidgetSize.Medium)]
    [InlineData(WidgetSize.Large)]
    public void Rows_are_styled_without_expressions_the_host_ignores(WidgetSize size)
    {
        var t = CardTemplates.Get(size, hasLocation: true);
        Assert.DoesNotContain("if(", t);
        Assert.DoesNotContain("\"isSubtle\": \"$", t);
        foreach (var flag in new[] { "${isNext}", "${isPast}", "${isLater}" }) Assert.Contains($"\"$when\": \"{flag}\"", t);
    }

    [Fact]
    public void Each_prayer_is_exactly_one_of_next_past_or_later()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var d = JsonDocument.Parse(CardData.Build(new DateTime(2027, 1, 15, 13, 45, 0), new LocationFix(30.0444, 31.2357, "Cairo"), tz, new WidgetSettings(), WidgetSize.Medium)).RootElement;
        foreach (var p in d.GetProperty("prayers").EnumerateArray())
            Assert.Equal(1, new[] { "isNext", "isPast", "isLater" }.Count(k => p.GetProperty(k).GetBoolean()));
    }}
