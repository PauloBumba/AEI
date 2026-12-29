using MediatR;

namespace AEI.BuildingBlocks.Application;

public interface ICommand<out TResponse> : IRequest<TResponse>;
public interface ICommand : IRequest;
public interface IQuery<out TResponse> : IRequest<TResponse>;

public interface IAuthorizedRequest
{
    IReadOnlyCollection<string> RequiredRoles { get; }
}

/// <summary>
/// Declara o resource explícito da entrada de audit deste request
/// (AuditBehavior); requests sem a interface continuam como
/// "ApplicationRequest".
/// </summary>
public interface IAuditableRequest
{
    string AuditResource { get; }
}

public interface ICacheableQuery
{
    string CacheKey { get; }
    TimeSpan? CacheDuration { get; }

    /// <summary>
    /// Tags de invalidação do CQRS: a resposta cacheada é indexada sob
    /// <c>tagidx:{tag}</c> e um comando com <c>CacheKeysToInvalidate</c>
    /// igual remove a entrada de todas as queries que declararam a tag.
    /// </summary>
    IReadOnlyCollection<string> CacheTags { get; }
}
