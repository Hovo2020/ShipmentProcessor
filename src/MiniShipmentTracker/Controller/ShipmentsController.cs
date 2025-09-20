using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using MiniShipmentTracker.Enums;
using MiniShipmentTracker.Interfaces;
using MiniShipmentTracker.Models;
using MiniShipmentTracker.Services;
using System;
using System.Text;
using System.Text.Json;

namespace MiniShipmentTracker.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ShipmentsController : ControllerBase
    {
        private readonly AppDbContext _context;
        //private readonly IMemoryCache _cache;
        private readonly IDistributedCacheWrapper _cache;
        private readonly IEventService _eventService;
        private const string CachePrefix = "shipment_";
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromSeconds(30);
        private const string topic = "shipment-events";

        public ShipmentsController(AppDbContext context, IDistributedCacheWrapper cache, IEventService eventService)
        {
            _context = context;
            _cache = cache;
            _eventService = eventService;
        }

        // POST: api/shipments
        [HttpPost]
        public async Task<ActionResult<Shipment>> CreateShipment(Shipment shipment)
        {
            if (await _context.Shipments.AnyAsync(s => s.TrackingNumber == shipment.TrackingNumber))
            {
                return BadRequest("Tracking number already exists.");
            }

            shipment.Status = ShipmentStatus.Created;
            _context.Shipments.Add(shipment);
            await _context.SaveChangesAsync();

            // Invalidate cache for this item 
            await _cache.RemoveAsync(CachePrefix + shipment.TrackingNumber);

            // Publish event
            //await _eventService.PublishEventAsync($"New shipment created: {shipment.TrackingNumber}");
            await _eventService.PublishEventAsync(topic, shipment);

            return CreatedAtAction(nameof(GetShipment), new { trackingNumber = shipment.TrackingNumber }, shipment);
        }

        // GET: api/shipments/AWB12345
        [HttpGet("{trackingNumber}")]
        public async Task<ActionResult<Shipment>> GetShipment(string trackingNumber)
        {
            //// Try to get from cache first
            //if (_cache.TryGetValue(CachePrefix + trackingNumber, out Shipment cachedShipment))
            //{
            //    return cachedShipment;
            //}

            // Try to get from cache first
            var cachedBytes = await _cache.GetAsync(CachePrefix + trackingNumber);

            if (cachedBytes != null)
            {
                // Deserialize from cache
                var cachedData = JsonSerializer.Deserialize<Shipment>(cachedBytes);
                if (cachedData != null)
                {
                    return cachedData;
                }
            }

            var shipment = await _context.Shipments.FirstOrDefaultAsync(s => s.TrackingNumber == trackingNumber);
            if (shipment == null)
            {
                return NotFound();
            }

            //// Add to cache
            //_cache.Set(CachePrefix + trackingNumber, shipment, _cacheExpiration);

            // Add to cache
            var serializedShipment = JsonSerializer.Serialize(shipment);
            var dataToCache = Encoding.UTF8.GetBytes(serializedShipment);
            var cacheOptions = new DistributedCacheEntryOptions().SetSlidingExpiration(_cacheExpiration);

            await _cache.SetAsync(CachePrefix + trackingNumber, dataToCache, cacheOptions);

            return shipment;
        }

        // PATCH: api/shipments/AWB12345
        [HttpPatch("{trackingNumber}")]
        public async Task<IActionResult> UpdateStatus(string trackingNumber, [FromBody] ShipmentStatus newStatus)
        {
            var shipment = await _context.Shipments.FirstOrDefaultAsync(s => s.TrackingNumber == trackingNumber);
            if (shipment == null)
            {
                return NotFound();
            }

            // Validate state transition
            if (!IsValidStatusTransition(shipment.Status, newStatus))
            {
                return BadRequest($"Invalid status transition from {shipment.Status} to {newStatus}.");
            }

            var oldStatus = shipment.Status;
            shipment.Status = newStatus;
            await _context.SaveChangesAsync();

            // Invalidate the cache for this item since it has been updated
            await _cache.RemoveAsync(CachePrefix + trackingNumber);

            // Publish event ASYNCHRONOUSLY
            await _eventService.PublishEventAsync(topic, shipment);

            return Ok(shipment);
        }

        private static bool IsValidStatusTransition(ShipmentStatus currentStatus, ShipmentStatus newStatus)
        {
            // Define allowed transitions
            return (currentStatus, newStatus) switch
            {
                (ShipmentStatus.Created, ShipmentStatus.InTransit) => true,
                (ShipmentStatus.InTransit, ShipmentStatus.Delivered) => true,
                _ => false // All other transitions are invalid
            };
        }
    }
}