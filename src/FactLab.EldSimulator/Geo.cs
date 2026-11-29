namespace FactLab.EldSimulator;

public readonly record struct GeoPoint(double Lat, double Lng);

public static class Geo
{
    private const double EarthRadiusKm = 6371.0;

    private static double ToRad(double deg) => deg * Math.PI / 180.0;
    private static double ToDeg(double rad) => rad * 180.0 / Math.PI;

    /// <summary>Great-circle distance between two points (haversine formula).</summary>
    public static double DistanceKm(GeoPoint a, GeoPoint b)
    {
        var dLat = ToRad(b.Lat - a.Lat);
        var dLng = ToRad(b.Lng - a.Lng);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(a.Lat)) * Math.Cos(ToRad(b.Lat)) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    /// <summary>Compass direction from a to b: 0 = north, 90 = east.</summary>
    public static double BearingDeg(GeoPoint a, GeoPoint b)
    {
        var y = Math.Sin(ToRad(b.Lng - a.Lng)) * Math.Cos(ToRad(b.Lat));
        var x = Math.Cos(ToRad(a.Lat)) * Math.Sin(ToRad(b.Lat)) -
                Math.Sin(ToRad(a.Lat)) * Math.Cos(ToRad(b.Lat)) * Math.Cos(ToRad(b.Lng - a.Lng));
        return (ToDeg(Math.Atan2(y, x)) + 360) % 360;
    }

    public static GeoPoint Interpolate(GeoPoint a, GeoPoint b, double fraction) =>
        new(a.Lat + (b.Lat - a.Lat) * fraction, a.Lng + (b.Lng - a.Lng) * fraction);
}
