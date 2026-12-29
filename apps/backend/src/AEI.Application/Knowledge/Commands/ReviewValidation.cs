using AEI.Application.Common;
using AEI.Application.Common.Interfaces;
using AEI.Application.Knowledge.Ports;
using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.Knowledge.Commands;

/// <summary>
/// Decisão do revisor humano sobre um item da fila de validação
/// (approved|rejected|needs_review). Reviewer vem do contexto
/// autenticado — nunca do cliente. Autorizado: Admin|Operator.
/// Cada decisão gera entrada AuditLog via AuditBehavior.
/// </summary>
public sealed record ReviewValidationCommand(
    int ValidationId, string Decision, string? Notes = null)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "ValidationRecord";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

public sealed class ReviewValidationCommandHandler(
    IValidationRecordRepository repo,
    ICurrentUserContext currentUser)
    : IRequestHandler<ReviewValidationCommand, bool>
{
    public async Task<bool> Handle(
        ReviewValidationCommand request, CancellationToken cancellationToken)
    {
        var record = await repo.FindByIdAsync(request.ValidationId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"ValidationRecord {request.ValidationId} não encontrado.");

        var reviewer = currentUser.UserName
            ?? currentUser.UserId?.ToString()
            ?? "unknown";
        record.Review(request.Decision, reviewer, request.Notes);
        return true;
    }
}
