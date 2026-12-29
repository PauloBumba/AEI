using System.Diagnostics;
using AEI.Application.Common.Interfaces;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Governance;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AEI.Application.Common.Behaviors;

/// <summary>
/// Auditoria de comandos (padrão InfraControl, adaptado ao AuditLog do
/// AEI): depois do handler ter sucesso, escreve uma entrada imutável em
/// AuditLogs — actor (utilizador autenticado ou "anonymous"/"system"),
/// action = nome do request, entityType = AuditResource do
/// IAuditableRequest (ou "ApplicationRequest"). Registado DEPOIS do
/// TransactionBehavior: a entrada commita na mesma transação dos dados.
/// Queries passam directo — leitura não é mutação auditável.
/// Apenas metadados são persistidos: payloads podem conter dados
/// pessoais ou segredos (BeforeJson/AfterJson ficam null — snapshots
/// de domínio são responsabilidade dos handlers que os conhecem).
/// </summary>
public sealed class AuditBehavior<TRequest, TResponse>(
    IAuditWriter auditWriter,
    ICurrentUserContext currentUser,
    ILogger<AuditBehavior<TRequest, TResponse>> logger)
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

        var stopwatch = Stopwatch.StartNew();
        var requestName = typeof(TRequest).Name;

        try
        {
            var response = await next();

            var resource = (request as IAuditableRequest)?.AuditResource
                ?? "ApplicationRequest";
            var actor = currentUser.IsAuthenticated
                ? currentUser.UserName ?? "unknown"
                : "anonymous";

            await auditWriter.WriteAsync(
                new AuditLog(actor, requestName, resource, DateTime.UtcNow),
                cancellationToken);

            stopwatch.Stop();
            logger.LogDebug(
                "Audit recorded for {RequestName} in {ElapsedMilliseconds} ms.",
                requestName, stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (Exception exception)
        {
            // Comando falhou → TransactionBehavior não commita nada,
            // logo não há mutação a auditar. A falha fica nos logs.
            logger.LogWarning(exception,
                "Command {RequestName} failed; no audit entry written.", requestName);
            throw;
        }
    }
}
