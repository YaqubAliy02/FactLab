using FactLab.Api.Domain;
using FactLab.Api.Features.Fleet.Hos;

namespace FactLab.Api.Features.Fleet;

/// <summary>What an ELD device sends every few seconds.</summary>
public record EldPingRequest(
    int TruckId,
    double Lat,
    double Lng,
    double SpeedKmh,
    double Heading,
    DutyStatus DutyStatus,
    DateTime? Timestamp);

public record DriverDto(int Id, string FullName, string LicenseNumber, string? Phone);

public record TruckDto(int Id, string PlateNumber, string Model, int? DriverId, string? DriverName);

public record TruckPositionDto(
    int Id,
    string PlateNumber,
    string Model,
    int? DriverId,
    string? DriverName,
    double? Lat,
    double? Lng,
    double? SpeedKmh,
    double? Heading,
    DutyStatus? DutyStatus,
    DateTime? LastSeenAt,
    HosSummary? Hos);

public record TrackPointDto(double Lat, double Lng, double SpeedKmh, DutyStatus DutyStatus, DateTime Timestamp);

public record DutyLogDto(DateTime From, DateTime To, IReadOnlyList<DutyPeriod> Periods);
