using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>Offline city names from the embedded GeoNames list (Windows' own lookup needs a retired Bing Maps key).</summary>
public class CityNameTests
{
    [Theory]
    [InlineData(30.0378, 31.4379, "New Cairo, Egypt")]
    [InlineData(30.0444, 31.2357, "Cairo, Egypt")]           // not the Bulaq section 1.8 km away
    [InlineData(21.4225, 39.8262, "Makkah, Saudi Arabia")]
    [InlineData(51.508, -0.128, "London, United Kingdom")]   // not Soho
    [InlineData(-6.2088, 106.8456, "Jakarta, Indonesia")]
    [InlineData(69.6492, 18.9553, "Tromsø, Norway")]
    public void Names_the_nearest_city(double lat, double lon, string expected) =>
        Assert.Equal(expected, CityFinder.Name(lat, lon));

    [Fact]
    public void Says_near_when_the_closest_city_is_30_to_100_km_away() =>
        Assert.Equal("Near Murzuk, Libya", CityFinder.Name(25.45, 13.92));

    [Theory]
    [InlineData(23.0, 12.0)]    // Sahara, 379 km from the nearest city
    [InlineData(0.0, -150.0)]   // open Pacific
    public void Gives_no_name_far_from_any_city(double lat, double lon) =>
        Assert.Null(CityFinder.Name(lat, lon));

    [Fact]
    public void Distance_wraps_across_the_date_line()
    {
        // Two points 0.2° apart across ±180° are ~22 km apart, not ~40,000 km.
        Assert.InRange(CityFinder.DistanceKm(-17.0, 179.9, -17.0, -179.9), 20, 24);
    }

    [Fact]
    public void Location_name_falls_back_to_coordinates()
    {
        Assert.Equal("Makkah, Saudi Arabia", LocationResolver.NameFor(21.4225, 39.8262));
        Assert.Equal("23.00°, 12.00°", LocationResolver.NameFor(23.0, 12.0));
    }
}
