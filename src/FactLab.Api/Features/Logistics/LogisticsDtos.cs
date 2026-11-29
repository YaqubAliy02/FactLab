using FactLab.Api.Domain;

namespace FactLab.Api.Features.Logistics;

public record WarehouseDto(int Id, string Name, string City, double Lat, double Lng);
public record CreateWarehouseRequest(string Name, string City, double Lat, double Lng);

public record OrderDto(
    int Id,
    string Code,
    string CustomerName,
    int OriginWarehouseId,
    string? OriginWarehouseName,
    string DestinationCity,
    double DestinationLat,
    double DestinationLng,
    double WeightKg,
    OrderStatus Status,
    DateTime CreatedAt);

public record CreateOrderRequest(
    string CustomerName,
    int OriginWarehouseId,
    string DestinationCity,
    double DestinationLat,
    double DestinationLng,
    double WeightKg);

public record ShipmentDto(
    int Id,
    int OrderId,
    string? OrderCode,
    int TruckId,
    string? TruckPlate,
    ShipmentStatus Status,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? DeliveredAt);

public record CreateShipmentRequest(int OrderId, int TruckId);

public record TrackingEventDto(long Id, string Type, string Message, double? Lat, double? Lng, DateTime Timestamp);
