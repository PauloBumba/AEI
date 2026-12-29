namespace AEI.BuildingBlocks.Infrastructure;

/// <summary>Cache genérico — implementação actual: in-memory; Redis é adapter futuro.</summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
}

/// <summary>Lock distribuído — coordenacao de workers em multiplas instancias.</summary>
public interface IDistributedLock
{
    Task<IAsyncDisposable?> AcquireAsync(
        string key,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);
}
