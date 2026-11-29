using FactLab.Api.Domain;

namespace FactLab.Api.Features.Fleet.Hos;

/// <summary>A period the driver spent in one duty status.</summary>
public record DutyPeriod(DutyStatus Status, DateTime Start, DateTime End)
{
    public double Hours => (End - Start).TotalHours;
    public bool IsRest => Status is DutyStatus.OffDuty or DutyStatus.Sleeper;
}

public record HosSummary(
    double DrivingHoursUsed,
    double DrivingHoursLeft,
    double WindowHoursUsed,
    double WindowHoursLeft,
    double DrivingSinceBreakHours,
    double BreakDueInHours,
    IReadOnlyList<string> Violations);

/// <summary>
/// Hours-of-service rules used by real ELDs (simplified US FMCSA property-carrier rules):
///  - 11-hour rule: max 11 hours driving after 10 hours off duty
///  - 14-hour rule: no driving after the 14th hour since coming on duty
///  - 30-minute rule: a 30-minute break is required after 8 hours of driving
/// </summary>
public static class HosCalculator
{
    public const double MaxDrivingHours = 11;
    public const double MaxWindowHours = 14;
    public const double ResetRestHours = 10;
    public const double BreakAfterDrivingHours = 8;
    public const double BreakLengthHours = 0.5;

    public static HosSummary Calculate(IEnumerable<DutyPeriod> periods, DateTime now)
    {
        // 1. Keep only the past, clip anything running past "now", sort by time.
        var timeline = periods
            .Where(p => p.Start < now)
            .Select(p => p with { End = p.End > now ? now : p.End })
            .Where(p => p.End > p.Start)
            .OrderBy(p => p.Start)
            .ToList();

        // 2. The shift starts after the latest rest of 10+ hours (off duty and sleeper count together).
        var shiftStart = DateTime.MinValue;
        DateTime? restRunStart = null;
        foreach (var p in timeline)
        {
            if (p.IsRest)
            {
                restRunStart ??= p.Start;
                if ((p.End - restRunStart.Value).TotalHours >= ResetRestHours)
                    shiftStart = p.End;
            }
            else
            {
                restRunStart = null;
            }
        }

        var shift = timeline
            .Where(p => p.End > shiftStart)
            .Select(p => p.Start < shiftStart ? p with { Start = shiftStart } : p)
            .ToList();

        // 3. Driving hours used in this shift.
        var drivingUsed = shift.Where(p => p.Status == DutyStatus.Driving).Sum(p => p.Hours);

        // 4. The 14-hour window starts at the first on-duty or driving period of the shift.
        var firstWork = shift.FirstOrDefault(p => !p.IsRest);
        var windowStart = firstWork?.Start;
        var windowUsed = windowStart is null ? 0 : (now - windowStart.Value).TotalHours;

        // 5. Driving since the last break of 30+ minutes (any non-driving status counts as a break).
        double sinceBreak = 0, maxSinceBreak = 0, nonDrivingRun = 0;
        foreach (var p in shift)
        {
            if (p.Status == DutyStatus.Driving)
            {
                nonDrivingRun = 0;
                sinceBreak += p.Hours;
                maxSinceBreak = Math.Max(maxSinceBreak, sinceBreak);
            }
            else
            {
                nonDrivingRun += p.Hours;
                if (nonDrivingRun >= BreakLengthHours)
                    sinceBreak = 0;
            }
        }

        // 6. Violations.
        var violations = new List<string>();
        if (drivingUsed > MaxDrivingHours)
            violations.Add($"11-hour driving limit exceeded ({drivingUsed:0.0} h driven)");

        if (windowStart is not null)
        {
            var windowEnd = windowStart.Value.AddHours(MaxWindowHours);
            var drivingAfterWindow = shift
                .Where(p => p.Status == DutyStatus.Driving && p.End > windowEnd)
                .Sum(p => (p.End - (p.Start > windowEnd ? p.Start : windowEnd)).TotalHours);
            if (drivingAfterWindow > 0)
                violations.Add($"Drove {drivingAfterWindow:0.0} h after the 14-hour window");
        }

        if (maxSinceBreak > BreakAfterDrivingHours)
            violations.Add("30-minute break missing after 8 hours of driving");

        return new HosSummary(
            DrivingHoursUsed: Math.Round(drivingUsed, 2),
            DrivingHoursLeft: Math.Round(Math.Max(0, MaxDrivingHours - drivingUsed), 2),
            WindowHoursUsed: Math.Round(windowUsed, 2),
            WindowHoursLeft: Math.Round(Math.Max(0, MaxWindowHours - windowUsed), 2),
            DrivingSinceBreakHours: Math.Round(sinceBreak, 2),
            BreakDueInHours: Math.Round(Math.Max(0, BreakAfterDrivingHours - sinceBreak), 2),
            Violations: violations);
    }
}
