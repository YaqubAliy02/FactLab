using FactLab.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FactLab.Api.Infrastructure;

/// <summary>
/// Entity Framework Core: maps each C# class to a PostgreSQL table.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Fleet / ELD
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Truck> Trucks => Set<Truck>();
    public DbSet<LocationPing> LocationPings => Set<LocationPing>();
    public DbSet<DutyStatusLog> DutyStatusLogs => Set<DutyStatusLog>();

    // Logistics
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<TrackingEvent> TrackingEvents => Set<TrackingEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Store enums as readable text in the database ("Driving", not 2).
        builder.Properties<DutyStatus>().HaveConversion<string>().HaveMaxLength(16);
        builder.Properties<OrderStatus>().HaveConversion<string>().HaveMaxLength(16);
        builder.Properties<ShipmentStatus>().HaveConversion<string>().HaveMaxLength(16);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Truck>().HasIndex(t => t.PlateNumber).IsUnique();
        model.Entity<Order>().HasIndex(o => o.Code).IsUnique();

        // Fast lookups: latest pings of a truck, open log of a driver.
        model.Entity<LocationPing>().HasIndex(p => new { p.TruckId, p.Timestamp });
        model.Entity<DutyStatusLog>().HasIndex(l => new { l.DriverId, l.StartedAt });
        model.Entity<TrackingEvent>().HasIndex(e => e.ShipmentId);
    }
}
