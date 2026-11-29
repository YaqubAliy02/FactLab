using FactLab.Api.Domain;
using FactLab.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FactLab.Api.Features.Logistics;

/// <summary>
/// Warehouses, orders, shipments and tracking events.
/// Order lifecycle:    Created -> Assigned -> InTransit -> Delivered   (or Cancelled before transit)
/// Shipment lifecycle: Planned -> InTransit -> Delivered
/// </summary>
public class LogisticsModule : IModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithTags("Logistics");

        // ---------- Warehouses ----------
        api.MapGet("/warehouses", async (AppDbContext db, CancellationToken ct) =>
            await db.Warehouses.AsNoTracking().OrderBy(w => w.Id)
                .Select(w => new WarehouseDto(w.Id, w.Name, w.City, w.Lat, w.Lng))
                .ToListAsync(ct));

        api.MapPost("/warehouses", async (CreateWarehouseRequest req, AppDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.City))
                return Results.BadRequest(new { error = "name_and_city_required" });

            var w = new Warehouse { Name = req.Name.Trim(), City = req.City.Trim(), Lat = req.Lat, Lng = req.Lng };
            db.Warehouses.Add(w);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/warehouses/{w.Id}", new WarehouseDto(w.Id, w.Name, w.City, w.Lat, w.Lng));
        });

        // ---------- Orders ----------
        api.MapGet("/orders", async (OrderStatus? status, AppDbContext db, CancellationToken ct) =>
        {
            var query = db.Orders.AsNoTracking();
            if (status is not null)
                query = query.Where(o => o.Status == status);
            return await query.OrderByDescending(o => o.CreatedAt).Select(ToOrderDto).ToListAsync(ct);
        });

        api.MapGet("/orders/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
            await db.Orders.AsNoTracking().Where(o => o.Id == id).Select(ToOrderDto).FirstOrDefaultAsync(ct)
                is { } order ? Results.Ok(order) : Results.NotFound());

        api.MapPost("/orders", async (CreateOrderRequest req, AppDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.CustomerName) || string.IsNullOrWhiteSpace(req.DestinationCity))
                return Results.BadRequest(new { error = "customer_and_destination_required" });
            if (req.WeightKg is <= 0 or > 40_000)
                return Results.BadRequest(new { error = "weight_must_be_between_1_and_40000_kg" });
            if (!await db.Warehouses.AnyAsync(w => w.Id == req.OriginWarehouseId, ct))
                return Results.BadRequest(new { error = "unknown_warehouse" });

            var order = new Order
            {
                Code = $"FL-{DateTime.UtcNow:yyMMddHHmmss}-{Random.Shared.Next(100, 999)}",
                CustomerName = req.CustomerName.Trim(),
                OriginWarehouseId = req.OriginWarehouseId,
                DestinationCity = req.DestinationCity.Trim(),
                DestinationLat = req.DestinationLat,
                DestinationLng = req.DestinationLng,
                WeightKg = req.WeightKg,
                CreatedAt = DateTime.UtcNow
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/orders/{order.Id}", order.Id);
        });

        api.MapPost("/orders/{id:int}/cancel", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var order = await db.Orders.FindAsync([id], ct);
            if (order is null)
                return Results.NotFound();
            if (order.Status is OrderStatus.InTransit or OrderStatus.Delivered)
                return Results.Conflict(new { error = "cannot_cancel_after_pickup", order.Status });

            order.Status = OrderStatus.Cancelled;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // ---------- Shipments ----------
        api.MapGet("/shipments", async (ShipmentStatus? status, AppDbContext db, CancellationToken ct) =>
        {
            var query = db.Shipments.AsNoTracking();
            if (status is not null)
                query = query.Where(s => s.Status == status);
            return await query.OrderByDescending(s => s.CreatedAt)
                .Select(s => new ShipmentDto(s.Id, s.OrderId, s.Order!.Code, s.TruckId, s.Truck!.PlateNumber,
                    s.Status, s.CreatedAt, s.StartedAt, s.DeliveredAt))
                .ToListAsync(ct);
        });

        // Assign an order to a truck.
        api.MapPost("/shipments", async (CreateShipmentRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var order = await db.Orders.FindAsync([req.OrderId], ct);
            if (order is null)
                return Results.BadRequest(new { error = "unknown_order" });
            if (order.Status != OrderStatus.Created)
                return Results.Conflict(new { error = "order_already_assigned_or_closed", order.Status });
            if (!await db.Trucks.AnyAsync(t => t.Id == req.TruckId, ct))
                return Results.BadRequest(new { error = "unknown_truck" });

            var now = DateTime.UtcNow;
            var shipment = new Shipment { OrderId = order.Id, TruckId = req.TruckId, CreatedAt = now };
            order.Status = OrderStatus.Assigned;
            db.Shipments.Add(shipment);
            await db.SaveChangesAsync(ct);

            await AddEventAsync(db, shipment, "Created", $"Order {order.Code} assigned to truck #{req.TruckId}", now, ct);
            return Results.Created($"/api/shipments/{shipment.Id}", shipment.Id);
        });

        // Truck picks up the cargo.
        api.MapPost("/shipments/{id:int}/start", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var shipment = await db.Shipments.Include(s => s.Order).FirstOrDefaultAsync(s => s.Id == id, ct);
            if (shipment is null)
                return Results.NotFound();
            if (shipment.Status != ShipmentStatus.Planned)
                return Results.Conflict(new { error = "shipment_not_planned", shipment.Status });

            var now = DateTime.UtcNow;
            shipment.Status = ShipmentStatus.InTransit;
            shipment.StartedAt = now;
            shipment.Order!.Status = OrderStatus.InTransit;
            await AddEventAsync(db, shipment, "PickedUp", "Cargo picked up, truck departed", now, ct);
            return Results.NoContent();
        });

        // Truck delivers the cargo. The event stores where the truck was (from its ELD).
        api.MapPost("/shipments/{id:int}/deliver", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var shipment = await db.Shipments.Include(s => s.Order).Include(s => s.Truck)
                .FirstOrDefaultAsync(s => s.Id == id, ct);
            if (shipment is null)
                return Results.NotFound();
            if (shipment.Status != ShipmentStatus.InTransit)
                return Results.Conflict(new { error = "shipment_not_in_transit", shipment.Status });

            var now = DateTime.UtcNow;
            shipment.Status = ShipmentStatus.Delivered;
            shipment.DeliveredAt = now;
            shipment.Order!.Status = OrderStatus.Delivered;
            await AddEventAsync(db, shipment, "Delivered", $"Delivered to {shipment.Order.DestinationCity}", now, ct,
                shipment.Truck?.LastLat, shipment.Truck?.LastLng);
            return Results.NoContent();
        });

        api.MapGet("/shipments/{id:int}/events", async (int id, AppDbContext db, CancellationToken ct) =>
            await db.TrackingEvents.AsNoTracking().Where(e => e.ShipmentId == id).OrderBy(e => e.Timestamp)
                .Select(e => new TrackingEventDto(e.Id, e.Type, e.Message, e.Lat, e.Lng, e.Timestamp))
                .ToListAsync(ct));
    }

    private static readonly System.Linq.Expressions.Expression<Func<Order, OrderDto>> ToOrderDto = o =>
        new OrderDto(o.Id, o.Code, o.CustomerName, o.OriginWarehouseId, o.OriginWarehouse!.Name,
            o.DestinationCity, o.DestinationLat, o.DestinationLng, o.WeightKg, o.Status, o.CreatedAt);

    private static async Task AddEventAsync(AppDbContext db, Shipment shipment, string type, string message,
        DateTime at, CancellationToken ct, double? lat = null, double? lng = null)
    {
        db.TrackingEvents.Add(new TrackingEvent
        {
            ShipmentId = shipment.Id, Type = type, Message = message, Lat = lat, Lng = lng, Timestamp = at
        });
        await db.SaveChangesAsync(ct);
    }
}
