using System.Net.Sockets;
using Npgsql;

namespace FactLab.Api.Infrastructure;

public static class DatabaseUnavailableHandler
{
    /// <summary>
    /// Turns "cannot reach PostgreSQL" errors into HTTP 503 with a JSON body.
    /// The map shows a red "database down" banner when it receives this.
    /// </summary>
    public static WebApplication UseDatabaseUnavailableHandler(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch (Exception ex) when (IsDatabaseDown(ex) && !context.Response.HasStarted)
            {
                app.Logger.LogWarning("Database unavailable: {Message}", ex.Message);
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "database_unavailable",
                    message = "The database is not reachable. Please try again shortly.",
                    host = Environment.MachineName
                });
            }
        });
        return app;
    }

    private static bool IsDatabaseDown(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
        {
            if (ex is NpgsqlException or SocketException or TimeoutException)
                return true;
        }
        return false;
    }
}
