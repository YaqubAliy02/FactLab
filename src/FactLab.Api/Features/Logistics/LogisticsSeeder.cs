using FactLab.Api.Domain;
using FactLab.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FactLab.Api.Features.Logistics;

/// <summary>
/// Demo logistics data: 7 warehouses in Uzbek cities, 8 orders, 4 shipments.
/// Runs after FleetSeeder (Order 10 > 0) because shipments need trucks.
/// </summary>
public class LogisticsSeeder : ISeeder
{
    public int Order => 10;

    public async Task SeedAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Warehouses.AnyAsync(ct))
            return;

        var warehouses = new[]
        {
            new Warehouse { Name = "Tashkent Central Hub", City = "Tashkent",  Lat = 41.2995, Lng = 69.2401 },
            new Warehouse { Name = "Samarkand Depot",      City = "Samarkand", Lat = 39.6542, Lng = 66.9597 },
            new Warehouse { Name = "Bukhara Depot",        City = "Bukhara",   Lat = 39.7681, Lng = 64.4556 },
            new Warehouse { Name = "Fergana Valley Hub",   City = "Fergana",   Lat = 40.3864, Lng = 71.7864 },
            new Warehouse { Name = "Namangan Depot",       City = "Namangan",  Lat = 40.9983, Lng = 71.6726 },
            new Warehouse { Name = "Urgench Depot",        City = "Urgench",   Lat = 41.5500, Lng = 60.6333 },
            new Warehouse { Name = "Termez Border Depot",  City = "Termez",    Lat = 37.2242, Lng = 67.2783 },
        };
        db.Warehouses.AddRange(warehouses);
        await db.SaveChangesAsync(ct);

        var now = DateTime.UtcNow;
        (string Customer, int From, string To, double Lat, double Lng, double Kg)[] orderData =
        [
            ("Artel Electronics",   0, "Samarkand", 39.6542, 66.9597, 12_500),
            ("Korzinka Retail",     1, "Bukhara",   39.7681, 64.4556,  8_200),
            ("UzAuto Parts",        0, "Andijan",   40.7821, 72.3442, 15_000),
            ("Akfa Building",       0, "Namangan",  40.9983, 71.6726, 18_700),
            ("Khorezm Cotton",      2, "Urgench",   41.5500, 60.6333, 21_000),
            ("Surkhan Fruits",      1, "Termez",    37.2242, 67.2783,  6_400),
            ("Makro Supermarkets",  0, "Jizzakh",   40.1158, 67.8422,  4_900),
            ("Navoi Mining Supply", 2, "Navoi",     40.0844, 65.3792,  9_300),
        ];

        var orders = orderData.Select((o, i) => new Order
        {
            Code = $"FL-{1001 + i}",
            CustomerName = o.Customer,
            OriginWarehouseId = warehouses[o.From].Id,
            DestinationCity = o.To,
            DestinationLat = o.Lat,
            DestinationLng = o.Lng,
            WeightKg = o.Kg,
            CreatedAt = now.AddHours(-(orderData.Length - i) * 3)
        }).ToList();
        db.Orders.AddRange(orders);
        await db.SaveChangesAsync(ct);

        // The first 4 orders are already on the road with trucks 1-4.
        var trucks = await db.Trucks.OrderBy(t => t.Id).Take(4).ToListAsync(ct);
        for (var i = 0; i < trucks.Count; i++)
        {
            var order = orders[i];
            order.Status = OrderStatus.InTransit;
            var shipment = new Shipment
            {
                OrderId = order.Id,
                TruckId = trucks[i].Id,
                Status = ShipmentStatus.InTransit,
                CreatedAt = order.CreatedAt.AddMinutes(30),
                StartedAt = order.CreatedAt.AddHours(1)
            };
            db.Shipments.Add(shipment);
            await db.SaveChangesAsync(ct);

            db.TrackingEvents.AddRange(
                new TrackingEvent { ShipmentId = shipment.Id, Type = "Created",
                    Message = $"Order {order.Code} assigned to truck {trucks[i].PlateNumber}", Timestamp = shipment.CreatedAt },
                new TrackingEvent { ShipmentId = shipment.Id, Type = "PickedUp",
                    Message = "Cargo picked up, truck departed", Timestamp = shipment.StartedAt.Value });
        }
        await db.SaveChangesAsync(ct);
    }
}
