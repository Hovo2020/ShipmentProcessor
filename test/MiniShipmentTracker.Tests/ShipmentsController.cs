using Microsoft.AspNetCore.Mvc;
using MiniShipmentTracker.Controllers;
using MiniShipmentTracker.Interfaces;
using MiniShipmentTracker.Models;
using MiniShipmentTracker.Services;
using Moq;
using System.Text.Json;

namespace MiniShipmentTracker.Tests
{
    public class ShipmentsControllerTests
    {
        // Declare the mocks as fields so they can be used in all tests
        private readonly Mock<IShipmentRepository> _mockRepo;
        private readonly Mock<IDistributedCacheWrapper> _mockCache;
        private readonly Mock<IEventService> _mockEventService; // The Kafka event service mock
        private readonly ShipmentsController _controller;
        private readonly JsonSerializerOptions _jsonOptions;
        private const string topic = "shipment-events";

        public ShipmentsControllerTests()
        {
            // 1. INITIALIZE ALL THE MOCKS in the constructor
            _mockRepo = new Mock<IShipmentRepository>();
            _mockCache = new Mock<IDistributedCacheWrapper>();
            _mockEventService = new Mock<IEventService>(); // Initialize the EventService mock

            _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            // 2. CREATE THE CONTROLLER INSTANCE, injecting all the mocks
            _controller = new ShipmentsController(
                context: null, // We don't need a real DbContext for these tests
                _mockCache.Object,
                _mockEventService.Object // Pass the mock object
            );
        }

        // Example test using the initialized _mockEventService
        [Fact]
        public async Task CreateShipment_ValidData_PublishesEvent()
        {
            // Arrange
            var newShipment = new Shipment
            {
                TrackingNumber = "TEST001",
                Recipient = "Test User",
                Address = "Test Address"
            };

            // Setup the repository mock
            _mockRepo.Setup(repo => repo.TrackingNumberExistsAsync("TEST001"))
                    .ReturnsAsync(false);
            _mockRepo.Setup(repo => repo.AddAsync(It.IsAny<Shipment>()));
            _mockRepo.Setup(repo => repo.SaveChangesAsync())
                    .Returns(Task.CompletedTask);

            // Setup the cache mock to do nothing when called
            _mockCache.Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.CreateShipment(newShipment);

            // Assert: Verify that PublishEventAsync was called
            _mockEventService.Verify(
                service => service.PublishEventAsync(topic, new Shipment()),
                Times.Once
            );
        }

        // More specific verification test
        [Fact]
        public async Task CreateShipment_ValidData_PublishesEventWithCorrectMessage()
        {
            // Arrange
            var newShipment = new Shipment
            {
                TrackingNumber = "TEST002",
                Recipient = "Test User",
                Address = "Test Address"
            };

            _mockRepo.Setup(repo => repo.TrackingNumberExistsAsync("TEST002"))
                    .ReturnsAsync(false);
            _mockRepo.Setup(repo => repo.AddAsync(It.IsAny<Shipment>()));
            _mockRepo.Setup(repo => repo.SaveChangesAsync())
                    .Returns(Task.CompletedTask);

            _mockCache.Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.CreateShipment(newShipment);

            // Assert: Verify that PublishEventAsync was called with a specific message
            _mockEventService.Verify(
                service => service.PublishEventAsync(topic, It.Is<Shipment>(s => s.TrackingNumber == "TEST002")),
                Times.Once
            );
        }

        // Test where the event should NOT be published
        [Fact]
        public async Task CreateShipment_DuplicateTrackingNumber_DoesNotPublishEvent()
        {
            // Arrange
            var newShipment = new Shipment
            {
                TrackingNumber = "DUPLICATE",
                Recipient = "Test User",
                Address = "Test Address"
            };

            // Simulate that the tracking number already exists
            _mockRepo.Setup(repo => repo.TrackingNumberExistsAsync("DUPLICATE"))
                    .ReturnsAsync(true);

            // Act - This should fail and return BadRequest
            var result = await _controller.CreateShipment(newShipment);

            // Assert: Verify that PublishEventAsync was NEVER called
            _mockEventService.Verify(
                service => service.PublishEventAsync(topic, It.IsAny<Shipment>()),
                Times.Never
            );

            // Also verify that the result is a BadRequest
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }
    }
}