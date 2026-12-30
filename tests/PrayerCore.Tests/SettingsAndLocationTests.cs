using PrayerCore;

namespace PrayerCore.Tests;

public class SettingsAndLocationTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("prayer-tests-").FullName;
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    sealed class FakeSource(LocationFix? fix) : ILocationSource
    {
        public int Calls;
        public Task<LocationFix?> TryGetAsync(CancellationToken ct) { Calls++; return Task.FromResult(fix); }
    }

    [Fact]
    public void Missing_settings_returns_defaults() =>
        Assert.Equal(new WidgetSettings(), new SettingsStore(_dir).Load());

    [Fact]
    public void Corrupt_settings_returns_defaults()
    {
        File.WriteAllText(Path.Combine(_dir, "settings.json"), "{not json");
        Assert.Equal(new WidgetSettings(), new SettingsStore(_dir).Load());
    }

    [Fact]
    public void Corrupt_cached_location_returns_null()
    {
        File.WriteAllText(Path.Combine(_dir, "location.json"), "garbage");
        Assert.Null(new SettingsStore(_dir).LoadCachedFix());
    }

    [Fact]
    public void Roundtrip_settings()
    {
        var s = new WidgetSettings(Method.UmmAlQura, AsrMethod.Hanafi, Use24h: true, ManualLat: 21.4, ManualLon: 39.8, ManualName: "Makkah");
        var store = new SettingsStore(_dir);
        store.Save(s);
        Assert.Equal(s, new SettingsStore(_dir).Load());
    }

    [Fact]
    public async Task Manual_override_wins()
    {
        var src = new FakeSource(new LocationFix(30, 31, "Cairo"));
        var r = new LocationResolver(src, new SettingsStore(_dir));
        var fix = await r.ResolveAsync(new WidgetSettings(ManualLat: 21.4, ManualLon: 39.8, ManualName: "Makkah"), default);
        Assert.Equal(new LocationFix(21.4, 39.8, "Makkah"), fix);
        Assert.Equal(0, src.Calls);
    }

    [Fact]
    public async Task Manual_override_without_name_uses_nearest_city()
    {
        var r = new LocationResolver(new FakeSource(null), new SettingsStore(_dir));
        var fix = await r.ResolveAsync(new WidgetSettings(ManualLat: 21.4225, ManualLon: 39.8262), default);
        Assert.Equal("Makkah, Saudi Arabia", fix!.DisplayName);
    }

    [Fact]
    public async Task Manual_override_far_from_any_city_uses_coordinates()
    {
        var r = new LocationResolver(new FakeSource(null), new SettingsStore(_dir));
        var fix = await r.ResolveAsync(new WidgetSettings(ManualLat: 23.0, ManualLon: 12.0), default);
        Assert.Equal("23.00°, 12.00°", fix!.DisplayName);
    }

    [Fact]
    public async Task Live_fix_is_cached()
    {
        var store = new SettingsStore(_dir);
        var live = new LocationFix(30, 31, "Cairo");
        var fix = await new LocationResolver(new FakeSource(live), store).ResolveAsync(new WidgetSettings(), default);
        Assert.Equal(live, fix);
        Assert.Equal(live, new SettingsStore(_dir).LoadCachedFix());
    }

    [Fact]
    public async Task Denied_location_uses_cache()
    {
        var store = new SettingsStore(_dir);
        store.SaveCachedFix(new LocationFix(25.2, 55.27, "Dubai"));
        var fix = await new LocationResolver(new FakeSource(null), store).ResolveAsync(new WidgetSettings(), default);
        Assert.Equal(new LocationFix(25.2, 55.27, "Dubai"), fix);
    }

    [Fact]
    public async Task No_location_no_cache_returns_null()
    {
        var fix = await new LocationResolver(new FakeSource(null), new SettingsStore(_dir)).ResolveAsync(new WidgetSettings(), default);
        Assert.Null(fix);
    }
}
