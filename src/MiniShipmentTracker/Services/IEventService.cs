using MiniShipmentTracker.Models;

namespace MiniShipmentTracker.Services
{
    public interface IEventService
    {
        Task PublishEventAsync(string topic, Shipment message);
    }
}