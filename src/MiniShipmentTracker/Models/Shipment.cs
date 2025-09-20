using MiniShipmentTracker.Enums;

namespace MiniShipmentTracker.Models
{
    public class Shipment
    {
        public int Id { get; set; }
        public string TrackingNumber { get; set; } = string.Empty;
        public string Recipient { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public ShipmentStatus Status { get; set; } = ShipmentStatus.Created;
    }
}