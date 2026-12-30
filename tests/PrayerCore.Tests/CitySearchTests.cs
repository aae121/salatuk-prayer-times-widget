using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>Typing a city name lists matching cities from the built-in GeoNames list, biggest first.</summary>
public class CitySearchTests
{
    [Theory]
    [InlineData("makkah", "Makkah", "Saudi Arabia", "Asia/Riyadh")]
    [InlineData("Mecca", "Makkah", "Saudi Arabia", "Asia/Riyadh")]     // common English spelling
    [InlineData("cairo", "Cairo", "Egypt", "Africa/Cairo")]           // not Cairo, Georgia (US)
    [InlineData("tromso", "Tromsø", "Norway", "Europe/Oslo")]          // plain letters find ø
    [InlineData("القاهرة", "Cairo", "Egypt", "Africa/Cairo")]          // Arabic
    [InlineData("مكة", "Makkah", "Saudi Arabia", "Asia/Riyadh")]
    [InlineData("alex", "Alexandria", "Egypt", "Africa/Cairo")]       // start of a name
    [InlineData("  DUBAI ", "Dubai", "United Arab Emirates", "Asia/Dubai")]
    public void Best_match_comes_first(string query, string name, string country, string timeZone)
    {
        var best = CityFinder.Search(query)[0];
        Assert.Equal((name, country, timeZone), (best.Name, best.Country, best.TimeZone));
    }

    [Fact]
    public void Real_names_rank_above_old_or_foreign_names()
    {
        // GeoNames lists historic names such as "Alexandria" for other cities; real Alexandrias come first.
        Assert.All(CityFinder.Search("alex", 4), c => Assert.StartsWith("Alex", c.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("zzqxv")]
    public void Nothing_to_list_for_empty_or_unknown_text(string query) => Assert.Empty(CityFinder.Search(query));

    [Fact]
    public void Lists_at_most_the_requested_number()
    {
        Assert.Equal(4, CityFinder.Search("san", 4).Count);
        var cairo = CityFinder.Search("cairo", 4);
        Assert.Equal(cairo.Count, cairo.Select(c => c.Id).Distinct().Count());
    }

    [Fact]
    public void A_listed_city_can_be_fetched_again_by_id()
    {
        var hit = CityFinder.Search("cairo")[0];
        var again = CityFinder.Get(hit.Id);
        Assert.Equal(hit, again);
        Assert.Null(CityFinder.Get(-1));
        Assert.Null(CityFinder.Get(int.MaxValue));
    }
}
