using Microsoft.Extensions.Caching.Distributed;
using MiniShipmentTracker.Interfaces;

namespace MiniShipmentTracker.Services
{
    public class DistributedCacheWrapper : IDistributedCacheWrapper
    {
        private readonly IDistributedCache _distributedCache;

        public DistributedCacheWrapper(IDistributedCache distributedCache)
        {
            _distributedCache = distributedCache;
        }

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            return _distributedCache.GetAsync(key, token);
        }

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            return _distributedCache.SetAsync(key, value, options, token);
        }

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            return _distributedCache.RemoveAsync(key, token);
        }
    }
}