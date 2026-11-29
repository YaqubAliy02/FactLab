namespace FactLab.Api.Domain;

public enum OrderStatus
{
    Created,
    Assigned,
    InTransit,
    Delivered,
    Cancelled
}

public enum ShipmentStatus
{
    Planned,
    InTransit,
    Delivered
}

public class Warehouse
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string City { get; set; }
    public double Lat { get; set; }
    public double Lng { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string CustomerName { get; set; }

    public int OriginWarehouseId { get; set; }
    public Warehouse? OriginWarehouse { get; set; }

    public required string DestinationCity { get; set; }
    public double DestinationLat { get; set; }
    public double DestinationLng { get; set; }

    public double WeightKg { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Created;
    public DateTime CreatedAt { get; set; }
}

/// <summary>An order loaded on a truck.</summary>
public class Shipment
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int TruckId { get; set; }
    public Truck? Truck { get; set; }

    public ShipmentStatus Status { get; set; } = ShipmentStatus.Planned;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

/// <summary>One step in a shipment's history (created, picked up, delivered...).</summary>
public class TrackingEvent
{
    public long Id { get; set; }
    public int ShipmentId { get; set; }
    public required string Type { get; set; }
    public required string Message { get; set; }
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public DateTime Timestamp { get; set; }
}
