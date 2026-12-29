using System.Collections.Concurrent;
using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.BuildingBlocks.Application;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Caching;

/// <summary>
/// ICacheService em memória do processo — implementação de desenvolvimento e
/// testes. O adapter Redis (StackExchange.Redis) entra quando o volume ou
/// multi-instância o justificar; a porta não muda.
/// Limitação honesta: cache não partilhado entre réplicas e sem persistência.
/// </summary>
public sealed class InMemoryCacheService(ILogger<InMemoryCacheService> logger) : ICacheService
{
    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new();
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _tagIndex = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record CacheEntry(string Json, DateTimeOffset? ExpiresAt);

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (!_entries.TryGetValue(key, out var entry))
            return Task.FromResult<T?>(default);

        if (entry.ExpiresAt is { } expiry && expiry <= DateTimeOffset.UtcNow)
        {
            _entries.TryRemove(key, out _);
            return Task.FromResult<T?>(default);
        }

        try
        {
            return Task.FromResult(JsonSerializer.Deserialize<T>(entry.Json, JsonOptions));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao desserializar cache {CacheKey}", key);
            _entries.TryRemove(key, out _);
            return Task.FromResult<T?>(default);
        }
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        _entries[key] = new CacheEntry(
            JsonSerializer.Serialize(value, JsonOptions),
            expiration is { } ttl ? DateTimeOffset.UtcNow + ttl : null);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _entries.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(_entries.ContainsKey(key));

    public Task<bool> TryAcquireAsync(string key, TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        // SET NX com TTL — idempotência de producers.
        var entry = new CacheEntry("\"1\"", DateTimeOffset.UtcNow + expiry);
        return Task.FromResult(_entries.TryAdd(key, entry));
    }

    public Task TagAsync(string tag, string key, TimeSpan? duration, CancellationToken cancellationToken = default)
    {
        var indexKey = CacheKeyBuilder.TagIndexKey(tag);
        _tagIndex.GetOrAdd(indexKey, _ => new ConcurrentDictionary<string, byte>())[key] = 1;
        return Task.CompletedTask;
    }

    public Task InvalidateTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        var indexKey = CacheKeyBuilder.TagIndexKey(tag);
        if (_tagIndex.TryRemove(indexKey, out var keys))
        {
            foreach (var key in keys.Keys)
                _entries.TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }
}
