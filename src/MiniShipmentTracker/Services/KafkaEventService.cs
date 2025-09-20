using Confluent.Kafka;
using MiniShipmentTracker.Models;
using System.Text.Json;

namespace MiniShipmentTracker.Services
{
    public class KafkaEventService : IEventService, IDisposable
    {
        private readonly IProducer<Null, string> _kafkaProducer;
        private const string TopicName = "shipment-status-updates"; // Kafka topic name

        public KafkaEventService(IProducer<Null, string> kafkaProducer)
        {
            _kafkaProducer = kafkaProducer;
        }

        public async Task PublishEventAsync(string topic, Shipment message) 
        {
            // 1. First, create a ProducerConfig object
            var producerConfig = new ProducerConfig
            {
                BootstrapServers = "localhost:9092", // Required: Kafka broker address(es)
                ClientId = "shipment-service-producer", // Optional: Client identifier
                MessageTimeoutMs = 30000, // Timeout for message delivery
                RequestTimeoutMs = 30000, // Timeout for network requests
                // DeliveryReportFields = "key,value,partition,offset,timestamp", // Debug info
                EnableIdempotence = true, // Exactly-once semantics
                Acks = Acks.All, // Wait for all replicas to acknowledge
                MessageSendMaxRetries = 3, // Number of retries
                RetryBackoffMs = 100, // Delay between retries
                LingerMs = 5, // Wait for batch accumulation
                BatchSize = 16384, // Batch size in bytes
                CompressionType = CompressionType.Snappy // Compression algorithm
            };

            // 2. Create a producer using the ProducerBuilder
            using var producer = new ProducerBuilder<string, string>(producerConfig)
                .Build();

            try
            {
                // Serialize to JSON string first
                var json = JsonSerializer.Serialize(message, new JsonSerializerOptions());

                var result = await producer.ProduceAsync(topic, new Message<string, string>
                {
                    Key = message.TrackingNumber, // Use a simple string key
                    Value = json
                });

                Console.WriteLine("Message delivered to {0} partition {1}",
                    result.Topic, result.Partition);
            }
            catch (ProduceException<string, Shipment> ex)
            {
                Console.WriteLine("Delivery failed for message to {Topic}", topic);
                throw;
            }
            finally
            {
                producer.Flush(TimeSpan.FromSeconds(5));
            }
        }

        public void Dispose()
        {
            _kafkaProducer?.Dispose();
        }
    }
}