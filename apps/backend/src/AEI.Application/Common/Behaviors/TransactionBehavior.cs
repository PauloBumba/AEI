using AEI.BuildingBlocks.Application;
using AEI.BuildingBlocks.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AEI.Application.Common.Behaviors;

/// <summary>
/// Commit centralizado: depois do handler, grava as alterações pendentes via
/// IUnitOfWork. Queries passam directo. O handler nunca chama SaveChanges —
/// a unidade de trabalho é do pipeline (padrão InfraControl).
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(
    IUnitOfWork unitOfWork,
    ILogger<TransactionBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is IQuery<TResponse>)
            return await next();

        var response = await next();
        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogDebug("Committed {Changes} changes for {RequestName}", changes, typeof(TRequest).Name);
        return response;
    }
}
