using Microsoft.Extensions.Caching.Distributed;

namespace MiniShipmentTracker.Interfaces
{
    public interface IDistributedCacheWrapper
    {
        Task<byte[]?> GetAsync(string key, CancellationToken token = default);
        Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default);
        Task RemoveAsync(string key, CancellationToken token = default);
    }
}