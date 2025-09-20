using Confluent.Kafka;
using MiniShipmentTracker.Models;
using System.Text.Json;

namespace MiniShipmentTracker.Serializer
{
    using Confluent.Kafka;
    using System.Text.Json;

    public class ShipmentSerializer : ISerializer<string>
    {
        public byte[] Serialize(string data, SerializationContext context)
        {
            if (data == null) return null;

            try
            {
                return JsonSerializer.SerializeToUtf8Bytes(data, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Failed to serialize Shipment object", ex);
            }
        }
    }
}
