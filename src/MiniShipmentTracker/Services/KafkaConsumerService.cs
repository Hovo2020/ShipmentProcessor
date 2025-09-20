using Confluent.Kafka;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using MiniShipmentTracker;
using MiniShipmentTracker.Interfaces;
using MiniShipmentTracker.Models;
using System.Text.Json;

public class KafkaConsumerService : BackgroundService
{
    private readonly IConsumer<string, string> _consumer;
    private readonly ILogger<KafkaConsumerService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public KafkaConsumerService(
        IConsumer<string, string> consumer,
        ILogger<KafkaConsumerService> logger,
        IServiceProvider serviceProvider)
    {
        _consumer = consumer;
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Subscribe to topics
        _consumer.Subscribe(new[] { "shipment-events", "tracking-updates" });

        _logger.LogInformation("Kafka consumer started listening to topics...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = _consumer.Consume(stoppingToken);

                await ProcessMessageAsync(consumeResult, stoppingToken);

                _consumer.Commit(consumeResult);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Consumer operation cancelled");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consuming Kafka message");
                await Task.Delay(1000, stoppingToken); // Wait before retrying
            }
        }
    }

    private async Task ProcessMessageAsync(ConsumeResult<string, string> message, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Received message: {Topic}/{Partition}/{Offset}",
                message.Topic, message.Partition, message.Offset);

            using var scope = _serviceProvider.CreateScope();

            switch (message.Topic)
            {
                case "shipment-events":
                    var shipmentEvent = JsonSerializer.Deserialize<Shipment>(message.Message.Value);
                    await ProcessShipmentEventAsync(shipmentEvent, scope, cancellationToken);
                    break;

                case "tracking-updates":
                    var trackingUpdate = JsonSerializer.Deserialize<TrackingUpdate>(message.Message.Value);
                    await ProcessTrackingUpdateAsync(trackingUpdate, scope, cancellationToken);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message: {Topic}/{Partition}/{Offset}",
                message.Topic, message.Partition, message.Offset);
            throw;
        }
    }

    private async Task ProcessShipmentEventAsync(Shipment shipment, IServiceScope scope, CancellationToken cancellationToken)
    {
        // Use whatever service you have available
        var repository = scope.ServiceProvider.GetRequiredService<IShipmentRepository>();
        var cacheService = scope.ServiceProvider.GetRequiredService<IDistributedCacheWrapper>();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Example: Update database and cache
        await repository.AddAsync(shipment);

        // Update cache with new shipment data
        var cacheKey = $"shipment:{shipment.TrackingNumber}";
        var serializedShipment = JsonSerializer.SerializeToUtf8Bytes(shipment);

        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1) // Adjust as needed
        };

        await cacheService.SetAsync(cacheKey, serializedShipment, cacheOptions, cancellationToken);
        _logger.LogInformation("Processed shipment event: {TrackingNumber}", shipment.TrackingNumber);
    }

    private async Task ProcessTrackingUpdateAsync(TrackingUpdate update, IServiceScope scope, CancellationToken cancellationToken)
    {
        var trackingService = scope.ServiceProvider.GetRequiredService<ITrackingService>();

        // Update tracking information
        await trackingService.ProcessTrackingUpdateAsync(update);

        _logger.LogInformation("Processed tracking update: {TrackingNumber}", update.TrackingNumber);
    }

    public override void Dispose()
    {
        _consumer.Close();
        _consumer.Dispose();
        base.Dispose();
    }
}