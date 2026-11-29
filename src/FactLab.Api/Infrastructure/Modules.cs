namespace FactLab.Api.Infrastructure;

/// <summary>
/// A feature that adds HTTP endpoints. Program.cs finds every IModule automatically,
/// so a teammate can add a new feature without editing Program.cs (no merge conflicts).
/// </summary>
public interface IModule
{
    void MapEndpoints(IEndpointRouteBuilder app);
}

/// <summary>Adds demo data on startup. Runs in ascending Order.</summary>
public interface ISeeder
{
    int Order { get; }
    Task SeedAsync(AppDbContext db, CancellationToken ct);
}

public static class ModuleExtensions
{
    private static IEnumerable<Type> FindImplementations<T>() =>
        typeof(ModuleExtensions).Assembly.GetTypes()
            .Where(t => typeof(T).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false });

    public static IServiceCollection AddSeeders(this IServiceCollection services)
    {
        foreach (var type in FindImplementations<ISeeder>())
            services.AddScoped(typeof(ISeeder), type);
        return services;
    }

    public static WebApplication MapModules(this WebApplication app)
    {
        foreach (var type in FindImplementations<IModule>())
            ((IModule)Activator.CreateInstance(type)!).MapEndpoints(app);
        return app;
    }
}
