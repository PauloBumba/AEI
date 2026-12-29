# ADR-002: Outbox/Inbox para eventos de integração

- **Estado**: aceite
- **Data**: 2026-12-22
- **Referência**: InfraControl `docs/06-MESSAGING-OUTBOX-RABBITMQ.md`, `adr/ADR-005-OUTBOX.md`

## Contexto

O AEI tem fluxos que cruzam processos: coletores → Kafka → normalizer →
`SocialPublications`; `nlp_worker` → análises; Research Desk → learning.
Publicar eventos directamente no broker após commit na BD pode perder
mensagens (crash entre commit e publish).

## Decisão

Padrão Outbox/Inbox idêntico ao InfraControl:

```
AggregateRoot.DomainEvents
→ SaveChangesAsync (override) → DispatchDomainEventsAsync(IMediator)
→ OutboxDispatchHandler<T> (open generic) → IDomainEventService
→ OutboxMessage na MESMA transação (Postgres)
→ OutboxDispatcherWorker (poll, batch, retry)
→ IEventBus → broker
→ consumers com idempotência via ProcessedMessage (EventId+Consumer único)
```

Regras:

- **Nunca** "DB commit → broker" sem garantia — o evento é uma linha na
  mesma transação.
- `DomainEvent.EventId` é `init` — o consumer usa o EventId original para
  idempotência; `get;` puro partiria o valor no round-trip JSON.
- Convenção: eventos concretos vivem em `AEI.Domain.Events` — o dispatcher
  resolve `AEI.Domain.Events.{EventType}` por nome.
- `IEventBus` actual é `LoggingEventBus` (transitório); o adapter
  MassTransit/RabbitMQ entra com o primeiro consumer real — o AEI já tem
  broker no compose.
- Instância única do worker por agora; lock distribuído (Redis) quando
  houver réplicas.

## Consequências

- Tabelas `outbox_messages` e `processed_messages` (EnsureCreated).
- Primeiro evento real: `UserRegisteredDomainEvent` (register da API).
- Eventos de domínio futuros: `PublicationIngested`, `NlpAnalysisCompleted`,
  `OfficialResultIngested`, `ResearchGapDetected`.
