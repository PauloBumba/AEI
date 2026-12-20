# AEI — Contratos de eventos

Envelope padrão: `schemas/event-envelope.schema.json` (JSON Schema draft 2020-12).

Campos obrigatórios: `EventId`, `EventType`, `EventVersion`, `OccurredAt`, `CorrelationId`.
Opcionais: `CausationId`, `SourceId`, `Payload`, `ModelVersion`.

## Eventos previstos

- `DataSource.Registered.v1`
- `SocialContent.Collected.v1`
- `SocialContent.Validated.v1`
- `SocialContent.AnalysisRequested.v1`
- `SocialContent.AnalysisCompleted.v1`
- `Election.AnalysisRequested.v1`

## Compatibilidade

- `EventVersion` segue semver (`major.minor`); consumers ignoram versões desconhecidas.
- Novos campos opcionais são retrocompatíveis; campos obrigatórios novos exigem `major` bump.
- Exemplos em `events/*.example.json` — validados contra o envelope.

## Regra

Backend e Python **não partilham modelos internos** — comunicam só por estes contratos.
