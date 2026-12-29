namespace AEI.Application.Common.Interfaces;

/// <summary>
/// Correlação do request actual — gravada no OutboxMessage para o worker
/// que consome logar sob o mesmo id da requisição que originou o evento.
/// </summary>
public interface ICurrentCorrelation
{
    string? Id { get; }
}
