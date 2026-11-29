using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace FactLab.EldSimulator;

/// <summary>
/// Waits for the API, loads the trucks, then every tick moves each truck and
/// POSTs its ELD ping to /api/eld/pings, exactly like a real device would.
/// </summary>
public sealed class SimulatorWorker(
    IHttpClientFactory httpFactory,
    IOptions<SimulatorOptions> options,
    ILogger<SimulatorWorker> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private record TruckInfo(int Id, string PlateNumber, DateTime? LastSeenAt);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var o = options.Value;
        logger.LogInformation("ELD simulator starting. API={Api}, time x{Scale}, tick {Tick}s",
            o.ApiBaseUrl, o.TimeScale, o.TickSeconds);

        var trucks = await LoadTrucksAsync(ct);
        var sims = trucks.Select((t, i) => new TruckSimulator(
                t.Id,
                UzbekRoutes.All[i % UzbekRoutes.All.Count],
                isViolator: t.Id == o.ViolatorTruckId))
            .ToList();

        foreach (var s in sims)
            logger.LogInformation("Truck #{Id} on route {Route} ({Km:0} km)", s.TruckId, s.Route.Name, s.Route.TotalKm);

        var tick = TimeSpan.FromSeconds(o.TickSeconds);
        var simulatedTick = tick * o.TimeScale;
        // The simulated clock runs ahead of real time. After a restart, continue from the
        // latest ping already stored, otherwise the API would ignore our "older" pings.
        var lastStored = trucks.Max(t => t.LastSeenAt) ?? DateTime.MinValue;
        var simulatedNow = lastStored > DateTime.UtcNow ? lastStored.ToUniversalTime() : DateTime.UtcNow;
        var failuresInARow = 0;

        using var timer = new PeriodicTimer(tick);
        while (await timer.WaitForNextTickAsync(ct))
        {
            simulatedNow += simulatedTick;
            foreach (var s in sims)
                s.Advance(simulatedTick);

            var results = await Task.WhenAll(sims.Select(s => SendPingAsync(s, simulatedNow, ct)));

            if (results.All(ok => ok))
            {
                if (failuresInARow > 0)
                    logger.LogInformation("API reachable again after {Count} failed ticks", failuresInARow);
                failuresInARow = 0;
            }
            else if (failuresInARow++ % 10 == 0)
            {
                // Log every 10th failure only, so a DB outage does not flood the logs.
                logger.LogWarning("Some pings failed ({Count} ticks in a row). Will keep retrying.", failuresInARow);
            }
        }
    }

    private async Task<bool> SendPingAsync(TruckSimulator s, DateTime timestamp, CancellationToken ct)
    {
        var (position, heading) = s.Position;
        var ping = new
        {
            truckId = s.TruckId,
            lat = Math.Round(position.Lat, 6),
            lng = Math.Round(position.Lng, 6),
            speedKmh = s.SpeedKmh,
            heading = Math.Round(heading, 1),
            dutyStatus = s.Status,
            timestamp
        };

        try
        {
            using var response = await httpFactory.CreateClient("api").PostAsJsonAsync("/api/eld/pings", ping, Json, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>Waits until the API is up and the database has trucks in it.</summary>
    private async Task<List<TruckInfo>> LoadTrucksAsync(CancellationToken ct)
    {
        while (true)
        {
            try
            {
                var trucks = await httpFactory.CreateClient("api")
                    .GetFromJsonAsync<List<TruckInfo>>("/api/trucks/positions", Json, ct);
                if (trucks is { Count: > 0 })
                    return trucks;
                logger.LogInformation("API is up but has no trucks yet, waiting...");
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogInformation("Waiting for API: {Message}", ex.Message);
            }
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
    }
}
