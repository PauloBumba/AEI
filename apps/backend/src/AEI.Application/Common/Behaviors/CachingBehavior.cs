using AEI.Application.Common.Interfaces;
using AEI.BuildingBlocks.Application;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AEI.Application.Common.Behaviors;

/// <summary>
/// Cache de queries: só actua em IQuery + ICacheableQuery. A chave inclui
/// utilizador + roles + hash dos parâmetros (CacheKeyBuilder); as respostas
/// são indexadas sob as CacheTags para invalidação por comandos.
/// </summary>
public sealed class CachingBehavior<TRequest, TResponse>(
    ICacheService cache,
    ICurrentUserContext currentUser,
    ILogger<CachingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IQuery<TResponse> || request is not ICacheableQuery cacheable)
            return await next();

        var key = $"aei:{CacheKeyBuilder.Build(cacheable.CacheKey, request, currentUser)}";
        // ExistsAsync primeiro: para value types (int, bool) um miss devolve
        // default(T) que não é null — sem a verificação haveria falso hit.
        if (await cache.ExistsAsync(key, cancellationToken))
        {
            var cached = await cache.GetAsync<TResponse>(key, cancellationToken);
            if (cached is not null)
            {
                logger.LogDebug("Cache hit for {CacheKey}", key);
                return cached;
            }
        }

        var response = await next();
        await cache.SetAsync(key, response, cacheable.CacheDuration ?? TimeSpan.FromMinutes(5), cancellationToken);
        foreach (var tag in cacheable.CacheTags.Where(tag => !string.IsNullOrWhiteSpace(tag)))
        {
            await cache.TagAsync(
                tag,
                key,
                cacheable.CacheDuration ?? TimeSpan.FromMinutes(5),
                cancellationToken);
        }
        logger.LogDebug("Cached response for {CacheKey}", key);
        return response;
    }
}
