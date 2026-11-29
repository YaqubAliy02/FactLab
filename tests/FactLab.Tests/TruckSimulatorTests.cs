using FactLab.EldSimulator;

namespace FactLab.Tests;

public class TruckSimulatorTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(2);

    /// <summary>Runs a truck for `hours` of simulated time and records the longest driving stretch.</summary>
    private static (double MaxDrivingStretch, HashSet<DutyStatus> SeenStatuses) Run(TruckSimulator truck, double hours)
    {
        var seen = new HashSet<DutyStatus>();
        double maxStretch = 0;
        var ticks = (int)(hours * 60 / Tick.TotalMinutes);

        for (var i = 0; i < ticks; i++)
        {
            truck.Advance(Tick);
            seen.Add(truck.Status);
            maxStretch = Math.Max(maxStretch, truck.DrivingSinceBreakHours);
        }
        return (maxStretch, seen);
    }

    [Fact]
    public void Safe_driver_never_drives_8_hours_without_a_break()
    {
        var truck = new TruckSimulator(1, UzbekRoutes.All[0], isViolator: false, seed: 42);

        var (maxStretch, seen) = Run(truck, hours: 72);

        Assert.True(maxStretch <= 8, $"drove {maxStretch:0.00} h without a break");
        Assert.Contains(DutyStatus.OffDuty, seen);
        Assert.Contains(DutyStatus.Sleeper, seen);
        Assert.Contains(DutyStatus.OnDuty, seen);
    }

    [Fact]
    public void Safe_driver_stays_under_the_11_hour_limit()
    {
        var truck = new TruckSimulator(1, UzbekRoutes.All[2], isViolator: false, seed: 7);
        double maxShiftDriving = 0;

        for (var i = 0; i < 72 * 30; i++)
        {
            truck.Advance(Tick);
            maxShiftDriving = Math.Max(maxShiftDriving, truck.ShiftDrivingHours);
        }

        Assert.True(maxShiftDriving <= 11, $"drove {maxShiftDriving:0.00} h in one shift");
    }

    [Fact]
    public void Violator_skips_breaks()
    {
        var truck = new TruckSimulator(6, UzbekRoutes.All[4], isViolator: true, seed: 3);

        var (maxStretch, _) = Run(truck, hours: 48);

        Assert.True(maxStretch > 8, "the violator should drive more than 8 hours without a break");
    }

    [Fact]
    public void Truck_stays_on_its_route_and_moves()
    {
        var truck = new TruckSimulator(2, UzbekRoutes.All[1], seed: 11);
        var start = truck.Km;

        for (var i = 0; i < 500; i++)
        {
            truck.Advance(Tick);
            Assert.InRange(truck.Km, 0, truck.Route.TotalKm);
        }

        Assert.NotEqual(start, truck.Km);
    }

    [Fact]
    public void Speed_is_zero_when_not_driving()
    {
        var truck = new TruckSimulator(3, UzbekRoutes.All[3], seed: 5);

        for (var i = 0; i < 2000; i++)
        {
            truck.Advance(Tick);
            if (truck.Status == DutyStatus.Driving)
                Assert.InRange(truck.SpeedKmh, 55, 85);
            else
                Assert.Equal(0, truck.SpeedKmh);
        }
    }
}
