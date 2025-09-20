using MiniShipmentTracker.Models;

namespace MiniShipmentTracker.Interfaces
{
    public interface IShipmentRepository
    {
        Task<Shipment?> GetByTrackingNumberAsync(string trackingNumber);
        Task<bool> TrackingNumberExistsAsync(string trackingNumber);
        Task AddAsync(Shipment shipment);
        Task SaveChangesAsync();
    }
}