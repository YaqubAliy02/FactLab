using FactLab.Api.Infrastructure;

namespace FactLab.Api.Features.Health;

public class HealthModule : IModule
{
    private static readonly string AppVersion = Environment.GetEnvironmentVariable("APP_VERSION") ?? "1.0.0";

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // Liveness: "is the process running?" Used by the Docker healthcheck.
        app.MapGet("/health/live", () => Results.Ok(new { status = "alive", host = Environment.MachineName }))
            .WithTags("Health");

        // Readiness: "can the app do its job?" Checks PostgreSQL too.
        // host = container ID, so you can see which replica answered when scaled.
        app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
        {
            bool databaseUp;
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(2));
                databaseUp = await db.Database.CanConnectAsync(timeout.Token);
            }
            catch
            {
                databaseUp = false;
            }

            var body = new
            {
                status = databaseUp ? "ok" : "degraded",
                database = databaseUp ? "up" : "down",
                host = Environment.MachineName,
                version = AppVersion,
                time = DateTime.UtcNow
            };
            return databaseUp ? Results.Ok(body) : Results.Json(body, statusCode: StatusCodes.Status503ServiceUnavailable);
        }).WithTags("Health");
    }
}
