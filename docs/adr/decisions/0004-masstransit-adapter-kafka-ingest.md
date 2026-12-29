# ADR 0004 — Adapter MassTransit: Kafka ingest → consumer .NET

- **Estado:** Aceite
- **Data:** 2026-12-27
- **Contexto:** AGENTS.md item 6 — primeiro consumer real; `IEventBus` era `LoggingEventBus` transitório.

## Decisão

1. **MassTransit 8.3.2** (mesma versão do backend legado) referenciado em `AEI.Infrastructure`: `MassTransit`, `MassTransit.RabbitMQ`, `MassTransit.Kafka`.
2. **Kafka rider** consome `aei.social.raw.v1` (grupo `aei-ingest-group`) com `TopicEndpoint<SocialContentCollectedEnvelope>` — contrato C# em `AEI.Application/Signals/Contracts` que espelha o envelope Python (`aei_collectors/kafka_events.py`) com `JsonPropertyName` snake_case/PascalCase explícitos.
3. **RabbitMQ** é o transporte do `IEventBus` via `MassTransitEventBus` (`IPublishEndpoint`), substituindo `LoggingEventBus` quando ativo. `CorrelationId` do outbox propaga-se como header.
4. **Gate de configuração:** `AddAeiMessaging` só liga brokers quando `Messaging:Enabled=true` + `ConnectionStrings:RabbitMq` (+ `Kafka:BootstrapServers` para o rider). Sem config, `LoggingEventBus` mantém-se — testes e dev não precisam de broker.
5. **Consumer `SocialContentCollectedConsumer`**: idempotência Inbox (`TryMarkProcessedAsync` + `ReleaseAsync` em falha — novo método do port), dedup de negócio por `ContentHash`/`(PlatformId, ExternalContentId)`, versões `!= 1.x` ignoradas, plataforma desconhecida/payload inválido → log + skip.

## Consequências

- O pipeline Kafka→Postgres fica operacional de ponta a ponta quando os brokers estiverem de pé (B8: runtime Docker por verificar).
- Filas RabbitMQ de tarefas (`aei.ingest.validate`, `aei.nlp.*`…) entram com os respetivos consumers — o bus já as suporta.
- `IInboxStore.ReleaseAsync` foi adicionado: claim-then-release garante que retry do broker reprocessa em vez de perder o evento.
- Sem DLQ dedicada ainda — inválidos são logados; DLQ `aei.dlq.*` entra com alertas operacionais.
