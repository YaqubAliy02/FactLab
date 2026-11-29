using FactLab.EldSimulator;

namespace FactLab.Tests;

public class GeoRouteTests
{
    private static readonly GeoPoint Tashkent = new(41.2995, 69.2401);
    private static readonly GeoPoint Samarkand = new(39.6542, 66.9597);

    [Fact]
    public void Distance_Tashkent_to_Samarkand_is_about_265_km()
    {
        // Straight-line distance is about 265 km (by road it is about 300 km).
        var km = Geo.DistanceKm(Tashkent, Samarkand);
        Assert.InRange(km, 255, 275);
    }

    [Fact]
    public void Bearing_due_east_is_90_degrees()
    {
        var bearing = Geo.BearingDeg(new GeoPoint(40, 60), new GeoPoint(40, 61));
        Assert.InRange(bearing, 89, 91);
    }

    [Fact]
    public void PositionAt_start_middle_and_end()
    {
        var route = new GeoRoute("test", [Tashkent, Samarkand]);

        Assert.Equal(Tashkent, route.PositionAt(0).Position);
        Assert.Equal(Samarkand, route.PositionAt(route.TotalKm).Position);

        var middle = route.PositionAt(route.TotalKm / 2).Position;
        Assert.InRange(middle.Lat, 40.4, 40.55);
    }

    [Fact]
    public void PositionAt_is_clamped_to_the_route()
    {
        var route = new GeoRoute("test", [Tashkent, Samarkand]);
        Assert.Equal(Samarkand, route.PositionAt(route.TotalKm + 500).Position);
        Assert.Equal(Tashkent, route.PositionAt(-10).Position);
    }

    [Fact]
    public void All_built_in_routes_are_inside_Uzbekistan()
    {
        foreach (var route in UzbekRoutes.All)
        {
            Assert.All(route.Points, p =>
            {
                Assert.InRange(p.Lat, 37, 46);
                Assert.InRange(p.Lng, 55, 74);
            });
            Assert.True(route.TotalKm > 100, $"{route.Name} is too short");
        }
    }
}
