namespace FactLab.Api.Domain;

/// <summary>The four ELD duty statuses, as on a real driver's daily log.</summary>
public enum DutyStatus
{
    OffDuty,
    Sleeper,
    Driving,
    OnDuty
}

public class Driver
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string LicenseNumber { get; set; }
    public string? Phone { get; set; }
}

public class Truck
{
    public int Id { get; set; }
    public required string PlateNumber { get; set; }
    public required string Model { get; set; }

    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }

    // Last known ELD state. Updated on every ping so the map query stays fast.
    public double? LastLat { get; set; }
    public double? LastLng { get; set; }
    public double? LastSpeedKmh { get; set; }
    public double? LastHeading { get; set; }
    public DutyStatus? LastDutyStatus { get; set; }
    public DateTime? LastSeenAt { get; set; }
}

/// <summary>One GPS + duty-status message sent by a truck's ELD device.</summary>
public class LocationPing
{
    public long Id { get; set; }
    public int TruckId { get; set; }
    public int? DriverId { get; set; }
    public double Lat { get; set; }
    public double Lng { get; set; }
    public double SpeedKmh { get; set; }
    public double Heading { get; set; }
    public DutyStatus DutyStatus { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime ReceivedAt { get; set; }
}

/// <summary>One continuous period in one duty status. EndedAt is null while it is still going.</summary>
public class DutyStatusLog
{
    public long Id { get; set; }
    public int DriverId { get; set; }
    public int TruckId { get; set; }
    public DutyStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
}
