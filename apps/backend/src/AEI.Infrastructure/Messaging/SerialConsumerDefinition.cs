using MassTransit;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// ConsumerDefinition que limita a 1 mensagem em processamento por
/// endpoint — as task queues fazem check-then-insert (dedup por
/// publicação/janela/owner) e processamento concorrente da mesma fila
/// corromperia esse dedup (ex.: duas NlpAnalyzeTask da mesma
/// publicação → duas ContentAnalysis). Serial por fila é aceitável
/// no MVP: filas distintas continuam em paralelo.
/// </summary>
public sealed class SerialConsumerDefinition<TConsumer>
    : ConsumerDefinition<TConsumer>
    where TConsumer : class, IConsumer
{
    public SerialConsumerDefinition()
    {
        ConcurrentMessageLimit = 1;
    }
}
