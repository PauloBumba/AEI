using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Options;

namespace AEI.Api;

// Decorator de IDistributedCache: se o Redis estiver indisponível,
// degrada para "sem cache" (leituras → null, escritas → ignoradas)
// em vez de rebentar todos os endpoints que dependem de cache.
public class ResilientDistributedCache(RedisCache inner) : IDistributedCache
{
    public byte[]? Get(string key)
    {
        try { return inner.Get(key); } catch { return null; }
    }

    public Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        => Safe(() => inner.GetAsync(key, token));

    public void Refresh(string key)
    {
        try { inner.Refresh(key); } catch { }
    }

    public Task RefreshAsync(string key, CancellationToken token = default)
        => Safe(async () => await inner.RefreshAsync(key, token));

    public void Remove(string key)
    {
        try { inner.Remove(key); } catch { }
    }

    public Task RemoveAsync(string key, CancellationToken token = default)
        => Safe(async () => await inner.RemoveAsync(key, token));

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        try { inner.Set(key, value, options); } catch { }
    }

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        => Safe(async () => await inner.SetAsync(key, value, options, token));

    static async Task<T> Safe<T>(Func<Task<T>> f, T fallback = default!)
    {
        try { return await f(); } catch { return fallback; }
    }

    static async Task Safe(Func<Task> f)
    {
        try { await f(); } catch { }
    }
}
