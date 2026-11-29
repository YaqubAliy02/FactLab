namespace FactLab.Api.Infrastructure;

public static class TimeUtils
{
    /// <summary>PostgreSQL timestamptz needs UTC. Treat "no time zone" as UTC.</summary>
    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
