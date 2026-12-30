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
    [InlineData("Small")] [InlineData("Medium")] [InlineData("Large")] [InlineData("NoLocation")] [InlineData("Customize")]
    public void Templates_paint_no_container_backgrounds(string name)
    {
        var template = name switch
        {
            "NoLocation" => CardTemplates.Get(WidgetSize.Medium, hasLocation: false),
            "Customize" => CustomizeForm.Template(),
            _ => CardTemplates.Get(Enum.Parse<WidgetSize>(name), hasLocation: true),
        };
        Assert.DoesNotMatch(new Regex("\"style\"\\s*:\\s*\"(accent|emphasis|good|attention|warning)\""), template);
        Assert.DoesNotContain("backgroundImage", template);
    }
}
