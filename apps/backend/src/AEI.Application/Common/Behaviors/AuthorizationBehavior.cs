using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.Common.Behaviors;

/// <summary>
/// Autorização por roles declarativas (IAuthorizedRequest.RequiredRoles):
/// OR entre as roles exigidas — basta uma concedida. Requests sem a
/// interface passam directo; requests autorizadas exigem sempre
/// autenticação, mesmo com RequiredRoles vazio.
/// </summary>
public sealed class AuthorizationBehavior<TRequest, TResponse>(
    ICurrentUserContext currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IAuthorizedRequest authorizedRequest)
            return await next();

        // Toda request autorizada exige usuário autenticado, mesmo sem role
        // declarada: sem isto a camada MediatR aceitaria chamadas anónimas
        // de dentro de workers ou chamadores que não passam pelo HTTP.
        if (!currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("Autenticação é necessária para esta requisição.");

        if (authorizedRequest.RequiredRoles.Count == 0)
            return await next();

        var grantedRoles = currentUser.Roles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var requiredRoleNames = authorizedRequest.RequiredRoles.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!grantedRoles.Overlaps(requiredRoleNames))
            throw new UnauthorizedAccessException(
                $"Roles ausentes: {string.Join(", ", requiredRoleNames.OrderBy(role => role, StringComparer.Ordinal))}");

        return await next();
    }
}
