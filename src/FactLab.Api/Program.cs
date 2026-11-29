using System.Text.Json.Serialization;
using FactLab.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from the environment (docker-compose + .env).
// It is never stored in the repository.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "ConnectionStrings__Default is not set. Start the app with docker compose (see README).");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Enums travel as text ("Driving"), not numbers (2).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Registers every ISeeder class in this project (demo data).
builder.Services.AddSeeders();

var app = builder.Build();

// If PostgreSQL is down, answer 503 + a clear JSON message instead of crashing.
app.UseDatabaseUnavailableHandler();

app.UseSwagger();
app.UseSwaggerUI();

// Serves the map dashboard from wwwroot/index.html.
app.UseDefaultFiles();
app.UseStaticFiles();

// Maps the endpoints of every IModule class in this project.
app.MapModules();

// Creates the tables and seeds demo data. Safe when 3 replicas start together.
await DbInitializer.InitializeAsync(app.Services, app.Logger);

app.Run();
