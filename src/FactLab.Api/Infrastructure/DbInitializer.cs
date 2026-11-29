using Microsoft.EntityFrameworkCore;

namespace FactLab.Api.Infrastructure;

public static class DbInitializer
{
    // Any fixed number. All replicas use the same one, so only one at a time can initialise.
    private const long AdvisoryLockKey = 424242;

    /// <summary>
    /// Creates the tables (if missing) and runs every seeder.
    /// Retries while PostgreSQL is still starting. A PostgreSQL advisory lock makes sure
    /// that when we run `--scale app=3`, only one replica creates tables at a time.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, ILogger logger, CancellationToken ct = default)
    {
        const int maxAttempts = 30;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await db.Database.OpenConnectionAsync(ct);
                try
                {
                    await db.Database.ExecuteSqlRawAsync($"SELECT pg_advisory_lock({AdvisoryLockKey})", ct);
                    await db.Database.EnsureCreatedAsync(ct);

                    var seeders = scope.ServiceProvider.GetServices<ISeeder>().OrderBy(s => s.Order);
                    foreach (var seeder in seeders)
                        await seeder.SeedAsync(db, ct);
                }
                finally
                {
                    await db.Database.ExecuteSqlRawAsync($"SELECT pg_advisory_unlock({AdvisoryLockKey})", ct);
                    await db.Database.CloseConnectionAsync();
                }

                logger.LogInformation("Database ready");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && !ct.IsCancellationRequested)
            {
                logger.LogWarning("Database not ready (attempt {Attempt}/{Max}): {Message}",
                    attempt, maxAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
            }
        }
    }
}
