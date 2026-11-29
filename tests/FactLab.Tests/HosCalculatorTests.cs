using FactLab.Api.Domain;
using FactLab.Api.Features.Fleet.Hos;

namespace FactLab.Tests;

/// <summary>Checks the hours-of-service rules: 11-hour, 14-hour and 30-minute break.</summary>
public class HosCalculatorTests
{
    private static readonly DateTime T0 = new(2026, 11, 1, 6, 0, 0, DateTimeKind.Utc);

    /// <summary>Builds a timeline from (status, hours) pairs starting at T0.</summary>
    private static (List<DutyPeriod> Periods, DateTime End) Timeline(params (DutyStatus Status, double Hours)[] steps)
    {
        var periods = new List<DutyPeriod>();
        var t = T0;
        foreach (var (status, hours) in steps)
        {
            var end = t.AddHours(hours);
            periods.Add(new DutyPeriod(status, t, end));
            t = end;
        }
        return (periods, t);
    }

    [Fact]
    public void Legal_day_has_no_violations()
    {
        var (periods, now) = Timeline(
            (DutyStatus.OffDuty, 10),
            (DutyStatus.OnDuty, 0.5),
            (DutyStatus.Driving, 4),
            (DutyStatus.OffDuty, 0.5),
            (DutyStatus.Driving, 4));

        var hos = HosCalculator.Calculate(periods, now);

        Assert.Empty(hos.Violations);
        Assert.Equal(8, hos.DrivingHoursUsed);
        Assert.Equal(3, hos.DrivingHoursLeft);
        Assert.Equal(9, hos.WindowHoursUsed);
    }

    [Fact]
    public void Driving_more_than_11_hours_is_a_violation()
    {
        var (periods, now) = Timeline(
            (DutyStatus.OffDuty, 10),
            (DutyStatus.Driving, 6),
            (DutyStatus.OffDuty, 0.5),
            (DutyStatus.Driving, 6));

        var hos = HosCalculator.Calculate(periods, now);

        Assert.Contains(hos.Violations, v => v.Contains("11-hour"));
        Assert.Equal(0, hos.DrivingHoursLeft);
    }

    [Fact]
    public void Missing_30_minute_break_after_8_hours_is_a_violation()
    {
        var (periods, now) = Timeline(
            (DutyStatus.OffDuty, 10),
            (DutyStatus.Driving, 9));

        var hos = HosCalculator.Calculate(periods, now);

        Assert.Contains(hos.Violations, v => v.Contains("30-minute"));
    }

    [Fact]
    public void A_short_stop_does_not_count_as_a_break()
    {
        // 20 minutes off duty is less than the required 30 minutes.
        var (periods, now) = Timeline(
            (DutyStatus.OffDuty, 10),
            (DutyStatus.Driving, 5),
            (DutyStatus.OffDuty, 20.0 / 60),
            (DutyStatus.Driving, 4));

        var hos = HosCalculator.Calculate(periods, now);

        Assert.Contains(hos.Violations, v => v.Contains("30-minute"));
    }

    [Fact]
    public void Driving_after_the_14_hour_window_is_a_violation()
    {
        var (periods, now) = Timeline(
            (DutyStatus.OffDuty, 10),
            (DutyStatus.OnDuty, 5),
            (DutyStatus.Driving, 5),
            (DutyStatus.OffDuty, 3),
            (DutyStatus.Driving, 2));    // ends 15 h after coming on duty

        var hos = HosCalculator.Calculate(periods, now);

        Assert.Contains(hos.Violations, v => v.Contains("14-hour"));
        Assert.Equal(0, hos.WindowHoursLeft);
    }

    [Fact]
    public void Ten_hours_of_rest_resets_the_shift()
    {
        var (periods, now) = Timeline(
            (DutyStatus.OffDuty, 10),
            (DutyStatus.Driving, 10),
            (DutyStatus.Sleeper, 10),    // reset
            (DutyStatus.Driving, 2));

        var hos = HosCalculator.Calculate(periods, now);

        Assert.Empty(hos.Violations);
        Assert.Equal(2, hos.DrivingHoursUsed);
        Assert.Equal(9, hos.DrivingHoursLeft);
    }

    [Fact]
    public void Open_period_is_cut_at_now()
    {
        var periods = new List<DutyPeriod> { new(DutyStatus.Driving, T0, T0.AddHours(100)) };

        var hos = HosCalculator.Calculate(periods, T0.AddHours(3));

        Assert.Equal(3, hos.DrivingHoursUsed);
    }
}
