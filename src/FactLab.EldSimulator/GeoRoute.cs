namespace FactLab.EldSimulator;

/// <summary>A road made of waypoints. Lets us ask "where am I after N km?"</summary>
public sealed class GeoRoute
{
    private readonly double[] _cumulativeKm;

    public string Name { get; }
    public IReadOnlyList<GeoPoint> Points { get; }
    public double TotalKm => _cumulativeKm[^1];

    public GeoRoute(string name, IReadOnlyList<GeoPoint> points)
    {
        if (points.Count < 2)
            throw new ArgumentException("A route needs at least 2 points", nameof(points));

        Name = name;
        Points = points;
        _cumulativeKm = new double[points.Count];
        for (var i = 1; i < points.Count; i++)
            _cumulativeKm[i] = _cumulativeKm[i - 1] + Geo.DistanceKm(points[i - 1], points[i]);
    }

    /// <summary>Position and heading after travelling `km` from the first point.</summary>
    public (GeoPoint Position, double HeadingDeg) PositionAt(double km)
    {
        km = Math.Clamp(km, 0, TotalKm);
        var i = 1;
        while (i < _cumulativeKm.Length - 1 && _cumulativeKm[i] < km)
            i++;

        var segmentStart = _cumulativeKm[i - 1];
        var segmentLength = _cumulativeKm[i] - segmentStart;
        var fraction = segmentLength <= 0 ? 0 : (km - segmentStart) / segmentLength;

        var a = Points[i - 1];
        var b = Points[i];
        return (Geo.Interpolate(a, b, fraction), Geo.BearingDeg(a, b));
    }
}

/// <summary>Real freight routes in Uzbekistan (main highway towns as waypoints).</summary>
public static class UzbekRoutes
{
    public static readonly IReadOnlyList<GeoRoute> All =
    [
        new("Tashkent - Samarkand (M39)",
        [
            new(41.2995, 69.2401), new(40.9365, 68.7614), new(40.4897, 68.7842),
            new(40.1158, 67.8422), new(39.8150, 67.4100), new(39.6542, 66.9597)
        ]),
        new("Samarkand - Bukhara",
        [
            new(39.6542, 66.9597), new(39.8987, 66.2561), new(40.0844, 65.3792),
            new(39.9100, 64.9200), new(39.7681, 64.4556)
        ]),
        new("Tashkent - Andijan (Kamchik pass)",
        [
            new(41.2995, 69.2401), new(41.0167, 70.1436), new(41.0800, 70.5300),
            new(40.5286, 70.9425), new(40.4700, 71.7200), new(40.7821, 72.3442)
        ]),
        new("Tashkent - Namangan",
        [
            new(41.2995, 69.2401), new(41.0167, 70.1436), new(41.0800, 70.5300),
            new(40.8936, 71.1083), new(40.9983, 71.6726)
        ]),
        new("Bukhara - Urgench",
        [
            new(39.7681, 64.4556), new(40.1300, 63.4500), new(40.9000, 62.3000),
            new(41.5500, 61.0000), new(41.5500, 60.6333)
        ]),
        new("Samarkand - Termez",
        [
            new(39.6542, 66.9597), new(39.0578, 66.8342), new(38.6200, 66.2500),
            new(38.2700, 67.9000), new(37.2242, 67.2783)
        ]),
    ];
}
