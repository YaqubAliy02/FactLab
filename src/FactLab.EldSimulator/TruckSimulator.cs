namespace FactLab.EldSimulator;

public enum DutyStatus
{
    OffDuty,
    Sleeper,
    Driving,
    OnDuty
}

/// <summary>
/// One simulated truck. Drives back and forth on its route and follows a driver's day:
///   OnDuty (loading)  ->  Driving  ->  OffDuty 30-min break before 8 h driving
///   ->  Driving  ->  Sleeper 10 h when the shift limit is reached
///   ->  OnDuty (unloading 45 min) at the end of the route, then drives back.
/// A "violator" driver skips breaks and drives too long, so the map shows HOS warnings.
/// </summary>
public sealed class TruckSimulator
{
    // Rules this driver follows (a safe driver stays a bit under the legal limits).
    private readonly double _driveLimitHours;
    private readonly double _windowLimitHours;
    private readonly bool _skipsBreaks;
    private readonly Random _random;

    private bool _forward = true;
    private bool _atRouteEnd;
    private double _stateHoursLeft;

    public int TruckId { get; }
    public GeoRoute Route { get; }
    public DutyStatus Status { get; private set; }
    public double Km { get; private set; }
    public double SpeedKmh { get; private set; }

    // Hours counters for the current shift.
    public double ShiftDrivingHours { get; private set; }
    public double ShiftElapsedHours { get; private set; }
    public double DrivingSinceBreakHours { get; private set; }

    public TruckSimulator(int truckId, GeoRoute route, bool isViolator = false, int? seed = null)
    {
        TruckId = truckId;
        Route = route;
        _skipsBreaks = isViolator;
        _driveLimitHours = isViolator ? 12.5 : 10.5;   // legal limit is 11
        _windowLimitHours = isViolator ? 15 : 13.5;    // legal limit is 14
        _random = new Random(seed ?? truckId);

        // Start each truck somewhere different so the map is not all in one place.
        Km = _random.NextDouble() * route.TotalKm * 0.8;
        _forward = _random.Next(2) == 0;
        ShiftDrivingHours = _random.NextDouble() * 4;
        ShiftElapsedHours = ShiftDrivingHours + 0.5;
        DrivingSinceBreakHours = Math.Min(ShiftDrivingHours, _random.NextDouble() * 5);
        Status = DutyStatus.Driving;
    }

    public (GeoPoint Position, double HeadingDeg) Position
    {
        get
        {
            var (position, heading) = Route.PositionAt(Km);
            return (position, _forward ? heading : (heading + 180) % 360);
        }
    }

    /// <summary>Moves the simulation forward by `elapsed` of simulated time.</summary>
    public void Advance(TimeSpan elapsed)
    {
        var hoursLeft = elapsed.TotalHours;
        var cruiseKmh = 70 + (_random.NextDouble() * 16 - 8);  // 62-78 km/h

        // One call can cross several state changes (e.g. arrive, unload, drive again).
        var guard = 0;
        while (hoursLeft > 1e-9 && guard++ < 100)
        {
            if (Status == DutyStatus.Driving)
                hoursLeft = Drive(hoursLeft, cruiseKmh);
            else
                hoursLeft = Wait(hoursLeft);
        }

        SpeedKmh = Status == DutyStatus.Driving ? Math.Round(cruiseKmh, 1) : 0;
    }

    private double Drive(double hoursLeft, double speedKmh)
    {
        var kmToEnd = _forward ? Route.TotalKm - Km : Km;
        var untilEnd = kmToEnd / speedKmh;
        // Break at 7h45m (not exactly 8h) so 2-minute ping rounding never looks like a violation.
        var untilBreak = _skipsBreaks ? double.MaxValue : 7.75 - DrivingSinceBreakHours;
        var untilShiftLimit = Math.Min(_driveLimitHours - ShiftDrivingHours, _windowLimitHours - ShiftElapsedHours);

        var step = Math.Max(0, Math.Min(hoursLeft, Math.Min(untilEnd, Math.Min(untilBreak, untilShiftLimit))));

        Km += (_forward ? 1 : -1) * step * speedKmh;
        Km = Math.Clamp(Km, 0, Route.TotalKm);
        ShiftDrivingHours += step;
        ShiftElapsedHours += step;
        DrivingSinceBreakHours += step;
        hoursLeft -= step;

        if (step >= untilEnd - 1e-9)
        {
            _atRouteEnd = true;
            Enter(DutyStatus.OnDuty, 0.75);      // unloading / loading
        }
        else if (step >= untilShiftLimit - 1e-9)
        {
            Enter(DutyStatus.Sleeper, 10);       // 10-hour reset
        }
        else if (step >= untilBreak - 1e-9)
        {
            Enter(DutyStatus.OffDuty, 0.5);      // 30-minute break
        }

        return hoursLeft;
    }

    private double Wait(double hoursLeft)
    {
        var step = Math.Min(hoursLeft, _stateHoursLeft);
        _stateHoursLeft -= step;
        hoursLeft -= step;
        if (Status != DutyStatus.Sleeper)
            ShiftElapsedHours += step;           // the 14-hour window keeps running

        if (_stateHoursLeft <= 1e-9)
            FinishState();
        return hoursLeft;
    }

    private void FinishState()
    {
        switch (Status)
        {
            case DutyStatus.OnDuty when _atRouteEnd:
                _atRouteEnd = false;
                _forward = !_forward;            // turn around
                Status = DutyStatus.Driving;
                break;
            case DutyStatus.OffDuty:
                DrivingSinceBreakHours = 0;
                Status = DutyStatus.Driving;
                break;
            case DutyStatus.Sleeper:
                ShiftDrivingHours = 0;
                ShiftElapsedHours = 0;
                DrivingSinceBreakHours = 0;
                Enter(DutyStatus.OnDuty, 0.25);  // pre-trip inspection
                break;
            default:
                Status = DutyStatus.Driving;
                break;
        }
    }

    private void Enter(DutyStatus status, double hours)
    {
        Status = status;
        _stateHoursLeft = hours;
        if (status is DutyStatus.OffDuty or DutyStatus.Sleeper && hours >= 0.5)
            DrivingSinceBreakHours = 0;
    }
}
