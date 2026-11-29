using FactLab.Api.Domain;
using FactLab.Api.Features.Fleet.Hos;
using FactLab.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FactLab.Api.Features.Fleet;

public class FleetModule : IModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithTags("Fleet & ELD");

        api.MapGet("/drivers", async (AppDbContext db, CancellationToken ct) =>
            await db.Drivers.AsNoTracking().OrderBy(d => d.Id)
                .Select(d => new DriverDto(d.Id, d.FullName, d.LicenseNumber, d.Phone))
                .ToListAsync(ct));

        api.MapGet("/trucks", async (AppDbContext db, CancellationToken ct) =>
            await db.Trucks.AsNoTracking().OrderBy(t => t.Id)
                .Select(t => new TruckDto(t.Id, t.PlateNumber, t.Model, t.DriverId, t.Driver != null ? t.Driver.FullName : null))
                .ToListAsync(ct));

        // The map calls this every 3 seconds: latest position + HOS status of every truck.
        api.MapGet("/trucks/positions", async (AppDbContext db, CancellationToken ct) =>
        {
            var trucks = await db.Trucks.AsNoTracking().Include(t => t.Driver).OrderBy(t => t.Id).ToListAsync(ct);
            var result = new List<TruckPositionDto>(trucks.Count);
            foreach (var t in trucks)
            {
                HosSummary? hos = null;
                if (t.DriverId is int driverId && t.LastSeenAt is DateTime now)
                {
                    var periods = await LoadPeriodsAsync(db, driverId, now.AddHours(-48), now, ct);
                    hos = HosCalculator.Calculate(periods, now);
                }
                result.Add(new TruckPositionDto(t.Id, t.PlateNumber, t.Model, t.DriverId, t.Driver?.FullName,
                    t.LastLat, t.LastLng, t.LastSpeedKmh, t.LastHeading, t.LastDutyStatus, t.LastSeenAt, hos));
            }
            return result;
        });

        // The trail drawn behind a truck on the map.
        api.MapGet("/trucks/{id:int}/track", async (int id, int? points, AppDbContext db, CancellationToken ct) =>
        {
            var take = Math.Clamp(points ?? 150, 1, 1000);
            var track = await db.LocationPings.AsNoTracking()
                .Where(p => p.TruckId == id)
                .OrderByDescending(p => p.Timestamp)
                .Take(take)
                .Select(p => new TrackPointDto(p.Lat, p.Lng, p.SpeedKmh, p.DutyStatus, p.Timestamp))
                .ToListAsync(ct);
            track.Reverse();
            return Results.Ok(track);
        });

        // The driver's daily log (the classic ELD graph): last N hours of duty periods.
        api.MapGet("/drivers/{id:int}/logs", async (int id, int? hours, AppDbContext db, CancellationToken ct) =>
        {
            var to = await DriverNowAsync(db, id, ct);
            var from = to.AddHours(-Math.Clamp(hours ?? 24, 1, 168));
            var periods = await LoadPeriodsAsync(db, id, from, to, ct);
            var clipped = periods
                .Select(p => p with { Start = p.Start < from ? from : p.Start })
                .ToList();
            return Results.Ok(new DutyLogDto(from, to, clipped));
        });

        api.MapGet("/drivers/{id:int}/hos", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            if (!await db.Drivers.AnyAsync(d => d.Id == id, ct))
                return Results.NotFound();
            var now = await DriverNowAsync(db, id, ct);
            var periods = await LoadPeriodsAsync(db, id, now.AddHours(-48), now, ct);
            return Results.Ok(HosCalculator.Calculate(periods, now));
        });

        // ELD ingest: every truck's device POSTs here.
        api.MapPost("/eld/pings", async (EldPingRequest req, AppDbContext db, CancellationToken ct) =>
        {
            if (req.Lat is < -90 or > 90 || req.Lng is < -180 or > 180 || req.SpeedKmh < 0)
                return Results.BadRequest(new { error = "invalid_coordinates_or_speed" });

            var truck = await db.Trucks.FirstOrDefaultAsync(t => t.Id == req.TruckId, ct);
            if (truck is null)
                return Results.NotFound(new { error = "unknown_truck", req.TruckId });

            var timestamp = TimeUtils.ToUtc(req.Timestamp ?? DateTime.UtcNow);

            // Ignore pings that arrive late (older than what we already have).
            if (truck.LastSeenAt is DateTime last && timestamp < last)
                return Results.Ok(new { ignored = true, reason = "older_than_last_ping" });

            truck.LastLat = req.Lat;
            truck.LastLng = req.Lng;
            truck.LastSpeedKmh = req.SpeedKmh;
            truck.LastHeading = req.Heading;
            truck.LastDutyStatus = req.DutyStatus;
            truck.LastSeenAt = timestamp;

            db.LocationPings.Add(new LocationPing
            {
                TruckId = truck.Id,
                DriverId = truck.DriverId,
                Lat = req.Lat,
                Lng = req.Lng,
                SpeedKmh = req.SpeedKmh,
                Heading = req.Heading,
                DutyStatus = req.DutyStatus,
                Timestamp = timestamp,
                ReceivedAt = DateTime.UtcNow
            });

            // A change of duty status closes the open log period and opens a new one.
            if (truck.DriverId is int driverId)
            {
                var open = await db.DutyStatusLogs
                    .Where(l => l.DriverId == driverId && l.EndedAt == null)
                    .OrderByDescending(l => l.StartedAt)
                    .FirstOrDefaultAsync(ct);

                if (open is null || open.Status != req.DutyStatus)
                {
                    if (open is not null)
                        open.EndedAt = timestamp;
                    db.DutyStatusLogs.Add(new DutyStatusLog
                    {
                        DriverId = driverId,
                        TruckId = truck.Id,
                        Status = req.DutyStatus,
                        StartedAt = timestamp
                    });
                }
            }

            await db.SaveChangesAsync(ct);
            return Results.Accepted();
        });
    }

    /// <summary>
    /// "Now" for a driver = the time of their truck's latest ping.
    /// (The simulator runs faster than real time, so we use its clock, not the server's.)
    /// </summary>
    private static async Task<DateTime> DriverNowAsync(AppDbContext db, int driverId, CancellationToken ct)
    {
        var last = await db.Trucks.Where(t => t.DriverId == driverId)
            .MaxAsync(t => (DateTime?)t.LastSeenAt, ct);
        return last ?? DateTime.UtcNow;
    }

    private static async Task<List<DutyPeriod>> LoadPeriodsAsync(
        AppDbContext db, int driverId, DateTime from, DateTime to, CancellationToken ct)
    {
        var logs = await db.DutyStatusLogs.AsNoTracking()
            .Where(l => l.DriverId == driverId && l.StartedAt < to && (l.EndedAt == null || l.EndedAt > from))
            .OrderBy(l => l.StartedAt)
            .ToListAsync(ct);

        return logs.Select(l => new DutyPeriod(l.Status, l.StartedAt, l.EndedAt ?? to)).ToList();
    }
}
