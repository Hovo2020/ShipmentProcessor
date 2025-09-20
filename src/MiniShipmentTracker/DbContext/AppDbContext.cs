using Microsoft.EntityFrameworkCore;
using MiniShipmentTracker.Models;

namespace MiniShipmentTracker
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Shipment> Shipments { get; set; }
    }
}