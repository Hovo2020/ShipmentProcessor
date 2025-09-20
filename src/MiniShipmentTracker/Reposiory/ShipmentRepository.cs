using Microsoft.EntityFrameworkCore;
using MiniShipmentTracker.Interfaces;
using MiniShipmentTracker.Models;

namespace MiniShipmentTracker.Repositories
{
    public class ShipmentRepository : IShipmentRepository
    {
        private readonly AppDbContext _context;

        public ShipmentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Shipment?> GetByTrackingNumberAsync(string trackingNumber)
        {
            return await _context.Shipments
                .FirstOrDefaultAsync(s => s.TrackingNumber == trackingNumber);
        }

        public async Task<bool> TrackingNumberExistsAsync(string trackingNumber)
        {
            return await _context.Shipments
                .AnyAsync(s => s.TrackingNumber == trackingNumber);
        }

        public async Task AddAsync(Shipment shipment)
        {
            await _context.Shipments.AddAsync(shipment);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}