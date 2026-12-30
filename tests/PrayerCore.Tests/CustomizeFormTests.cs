using System.Text.Json;
using PrayerCore;

namespace PrayerCore.Tests;

public class CustomizeFormTests
{
    [Fact]
    public void Parse_reads_all_fields()
    {
        var s = CustomizeForm.Parse("""{"method":"UmmAlQura","asr":"Hanafi","use24h":"true","manualName":"Makkah","manualLat":"21.4225","manualLon":39.8262}""", new WidgetSettings());
        Assert.Equal(new WidgetSettings(Method.UmmAlQura, AsrMethod.Hanafi, true, 21.4225, 39.8262, "Makkah"), s);
    }

    [Fact]
    public void Empty_coordinates_clear_manual_location()
    {
        var current = new WidgetSettings(ManualLat: 1, ManualLon: 2, ManualName: "X");
        var s = CustomizeForm.Parse("""{"method":"Egyptian","asr":"Standard","use24h":"false","manualName":"","manualLat":"","manualLon":""}""", current);
        Assert.Null(s.ManualLat);
        Assert.Null(s.ManualLon);
        Assert.Null(s.ManualName);
    }

    [Theory]
    [InlineData("""{"manualLat":"95","manualLon":"10"}""")]
    [InlineData("""{"manualLat":"10","manualLon":"200"}""")]
    [InlineData("""{"manualLat":"abc","manualLon":"10"}""")]
    [InlineData("""{"manualLat":"10"}""")]
    public void Invalid_coordinates_are_ignored(string json)
    {
        var s = CustomizeForm.Parse(json, new WidgetSettings());
        Assert.Null(s.ManualLat);
        Assert.Null(s.ManualLon);
    }

    [Fact]
    public void Unknown_or_missing_values_keep_current()
    {
        var current = new WidgetSettings(Method.Dubai, AsrMethod.Hanafi, Use24h: true);
        var s = CustomizeForm.Parse("""{"method":"Nope"}""", current);
        Assert.Equal(current, s);
    }

    [Fact]
    public void Malformed_json_keeps_current()
    {
        var current = new WidgetSettings(Method.Turkey);
        Assert.Equal(current, CustomizeForm.Parse("{oops", current));
    }

    [Fact]
    public void Template_is_valid_and_data_reflects_settings()
    {
        var t = JsonDocument.Parse(CustomizeForm.Template(CustomizePage.Settings)).RootElement;
        Assert.Equal("1.6", t.GetProperty("version").GetString());

        var d = JsonDocument.Parse(CustomizeForm.BuildData(new WidgetSettings(Method.Qatar, AsrMethod.Hanafi, true))).RootElement;
        Assert.Equal("Qatar", d.GetProperty("method").GetString());
        Assert.Equal("Hanafi", d.GetProperty("asr").GetString());
        Assert.Equal("true", d.GetProperty("use24h").GetString());
        Assert.Equal(11, d.GetProperty("methods").GetArrayLength());
    }
}
