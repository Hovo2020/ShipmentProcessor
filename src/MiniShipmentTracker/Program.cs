using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.StackExchangeRedis; // Add this using directive at the top of the file
using MiniShipmentTracker;
using MiniShipmentTracker.Interfaces;
using MiniShipmentTracker.Repositories;
using MiniShipmentTracker.Serializer;
using MiniShipmentTracker.Services;
using System.Text.Json.Serialization;

/*

Summary of What We've Built:
Structured API with POST, GET, PATCH.

Enum-based Status for strong typing and validation.

Caching with IMemoryCache (30-second TTL).

Event-Driven Simulation using a service that logs to console (simulating Kafka).

Robust State Transition Logic to validate status changes.

Unit Tests covering creation, retrieval, updates, and invalid operations. 

 */

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    // ... any other Swagger config you have ...

    // Add a server URL to force Swagger to use HTTPS
    c.AddServer(new Microsoft.OpenApi.Models.OpenApiServer
    {
        Url = "https://localhost:7273", // Use your HTTPS URL here
        Description = "Local Development Server"
    });
});

builder.Services.AddScoped<IShipmentRepository, ShipmentRepository>(); // Register the repository


// Register the DbContext with an in-memory database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("ShipmentsDb"));

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    // Optional: Set a unique instance name to avoid key collisions
    options.InstanceName = "MiniShipmentTracker_";
});

builder.Services.AddScoped<IDistributedCacheWrapper, DistributedCacheWrapper>();

// REGISTER KAFKA PRODUCER AS A SINGLETON
// Configure Kafka Producer Config
builder.Services.AddSingleton<IProducer<Null, string>>(provider =>
{
    var bootstrapServers = builder.Configuration["Kafka:BootstrapServers"];

    var config = new ProducerConfig
    {
        BootstrapServers = bootstrapServers,
        MessageTimeoutMs = 5000,
        EnableIdempotence = true,
        Acks = Acks.All
    };

    return new ProducerBuilder<Null, string>(config)
        .SetValueSerializer(new ShipmentSerializer()) // Custom serializer
        .SetErrorHandler((_, error) =>
            Console.WriteLine($"Kafka Error: {error.Reason}"))
        .Build();
});

// Add to the services section
builder.Services.AddScoped<IEventService, KafkaEventService>();

// Register the memory cache (for the advanced caching challenge)
builder.Services.AddMemoryCache();

// 1. Define a CORS policy name
var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

// 2. Add CORS services and configure a policy
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
        policy =>
        {
            policy.AllowAnyOrigin() // For development, allows ANY origin (like Swagger, your browser)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();

// 3. USE the CORS policy - This must be placed after builder.Build() and before any middleware like UseAuthorization() or MapControllers()
app.UseCors(MyAllowSpecificOrigins);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
