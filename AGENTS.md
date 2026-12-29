# AGENTS.md — Regras para Agentes de IA no AEI

> Vinculante para qualquer agente (Devin, Claude, Copilot) que sugira ou escreva código neste repositório.
> O AEI é um **observatório eleitoral preditivo de Angola (ciclo 2027)** — plataforma pública, sem login, com Research Desk, dashboards e estimativas com incerteza declarada.

## Leitura obrigatória antes de codar

1. `AEI.md` — visão do produto
2. `docs/product/MVP_SCOPE.md` + `docs/product/FUNCTIONAL_SPECIFICATION.md` — escopo e rotas oficiais
3. `docs/data/DOMAIN_MODEL.md` — **modelo de domínio oficial** (ADR 0010: fonte de verdade)
4. `docs/architecture/DDD_CQRS_CLEAN.md` — estrutura de camadas e bounded contexts
5. `docs/architecture/EVENT_DRIVEN_ARCHITECTURE.md` — contrato de eventos (Kafka/RabbitMQ)
6. `docs/adr/decisions/` — ADRs do novo backend
7. Referência de arquitectura realizada: `/home/bumba/Documentos/GitHub/InfraControl-/` (padrão a seguir)

**Nunca desviar do modelo documentado.** Se o código precisar divergir de `DOMAIN_MODEL.md` ou de um ADR, parar e perguntar — não assumir.

## Arquitectura do backend (obrigatória)

Solution: `apps/backend/AEI.sln` — padrão InfraControl, Clean Architecture + DDD + CQRS.

```
src/AEI.BuildingBlocks   ApiResponse, BaseCommand/BaseQuery, ICommand/IQuery,
                         IAuthorizedRequest, ICurrentUserContext, IDomainEvent,
                         IRepository/IUnitOfWork — partilhado, sem deps de domínio
src/AEI.Domain           bounded contexts em pastas: Electoral, Territorial,
                         Knowledge, Documents, Parties, Claims, Research,
                         Signals, Governance + Common (Entity/AggregateRoot/
                         DomainEvent) + Events/ (eventos concretos)
src/AEI.Application      slices por módulo: Commands/, Queries/, Ports/,
                         handlers MediatR — depende só de Domain+BuildingBlocks
src/AEI.Infrastructure   AeiDbContext, Auth (AeiUser IdentityUser<Guid>),
                         Persistence/Configurations, Repositories/, Messaging/,
                         Services/DependencyInjection.cs (AddInfrastructure)
src/AEI.Api              controllers finos → IMediator/serviços → ApiResponse
tests/AEI.IntegrationTests
```

### Regras de dependência (inalteráveis)

- `Domain` → nada externo (sem EF Core, sem MediatR concreto — só `MediatR.Contracts` para `INotification`)
- `Application` → `Domain` + `BuildingBlocks` — nunca `Infrastructure`
- `Infrastructure` → implementa ports da `Application`
- `Api` → composition root apenas; **proibido** lógica de negócio em controllers
- Namespaces: `AEI.{Camada}.{Contexto}.{Slice}` (ex.: `AEI.Application.Electoral.Queries`)

## Padrões obrigatórios (copiar do InfraControl, nunca inventar)

| Elemento | Padrão |
|---|---|
| Command | `BaseCommand`/`BaseCommand<T>` (+ `IAuthorizedRequest` quando autenticado) — nunca `IRequest` cru |
| Query | `BaseQuery<T>` (cache via `CacheTags`/`CacheDuration`) — nunca `IQuery` cru |
| Resposta API | envelope `ApiResponse<T>` (`isSuccess`/`data`/`errors`) — erros em **pt-BR** |
| Erros | `ArgumentException`→400, `KeyNotFoundException`→404, `UnauthorizedAccessException`→401, `InvalidOperationException`→409 via `GlobalExceptionHandler` |
| Persistência | porta `I*Repository` na Application + `*Repository` na Infrastructure |
| Domínio | entidades com setters privados + factories; `AggregateRoot` levanta `DomainEvent`s |
| Eventos | concretos em `AEI.Domain.Events` (dispatcher resolve por nome); `EventId` é `init` |
| Roles | `AeiRoles` (Admin/Operator/Viewer) — nunca hardcodar strings de role |

## Testes — SOMENTE integração

- **Não criar** projectos UnitTests nem ArchitectureTests — o utilizador descartou-os.
- `tests/AEI.IntegrationTests` com **xunit + Testcontainers (`postgres:17-alpine`) + WebApplicationFactory ou ServiceCollection directa**.
- Correr: `TESTCONTAINERS_RYUK_DISABLED=true dotnet test tests/AEI.IntegrationTests` (obrigatório neste ambiente — Docker Hub exige auth para o ryuk).
- **Sem teste de integração a passar, não há entrega.** Cobrir: caminho feliz, filtros, vazio honesto, idempotência, falhas de dependência.

## Dados e schema

- O legado (`apps/backend/AEI.Api` + BD `aei`) **continua a correr** — não partir nada.
- Tabelas legadas são **PascalCase com chaves `int` identity** — entidades que as mapeiam usam `int`, não o `Entity` base (Guid). Novas tabelas de contexto novo podem usar o modelo rico do `DOMAIN_MODEL.md`.
- `DOMAIN_MODEL.md` é a fonte de verdade: `Person ≠ Candidacy ≠ cargo`, `ElectoralResult` versionado (nunca UPDATE destrutivo — `supersedes`), `TerritoryVersion` para geografia histórica, `SourceClaim` com proveniência obrigatória.
- Zero ≠ ausência ≠ desconhecido — representações honestas de falta de dados.

## Eventos e mensageria

- Outbox/Inbox já implementado (`outbox_messages`/`processed_messages`). **Nunca** publicar no broker sem passar pelo outbox — a linha commita na mesma transação dos dados.
- `IEventBus` é porta — hoje `LoggingEventBus`; adapter MassTransit/RabbitMQ entra com o primeiro consumer real.
- Kafka recebe **ingestão** (coletores Python → `aei.*` topics); RabbitMQ recebe **task queues**. Contrato de evento em `docs/architecture/EVENT_DRIVEN_ARCHITECTURE.md` §4.
- Consumers devem usar `IInboxStore.TryMarkProcessedAsync(eventId, consumer)` para idempotência.

## O que NÃO fazer

- Não criar endpoints de pesquisa web/RAG no fluxo principal — o observatório responde com dados AEI ou diz honestamente que não tem (decisão "Opção A").
- Não inventar dados oficiais (resultados 2017 sem `OfficialResults` = "sem dados", nunca fabricados).
- Não adicionar dependências sem necessidade — preferir o que o InfraControl já usa (MediatR, EF Core, Npgsql, Identity).
- Não usar credenciais reais em código/config — secrets em env/user-secrets.
- Não fazer `git push` nem commits sem pedido explícito.
- Não apagar nem migrar dados do legado sem backup e confirmação.

## Documentação é parte da entrega

- Toda slice nova → entrada em `CHANGELOG.md` + ADR em `docs/adr/decisions/` quando houver decisão estrutural.
- Actualizar `PROJECT_STATUS.md` quando o estado de uma entrega mudar.
- Backup antes de migrações grandes: `/home/bumba/backups/` (padrão `aei_code_*.tar.gz` + `aei_db_*.dump`).

## Contextos e ordem sugerida (alinhada ao MVP_SCOPE)

1. ~~Identity~~ ✅ · ~~Outbox/Inbox~~ ✅ · ~~Electoral (read)~~ ✅
2. **Signals** — SocialPublications/ContentAnalyses/AttentionMetrics (Entrega 7, dados reais na BD)
3. **Electoral commands** — ingestão versionada de resultados (`ResultPublished`)
4. **Research** — migrar Research Desk para CQRS
5. **Territorial/Knowledge/Documents/Claims/Governance** — à medida que o MVP exigir
6. **MassTransit adapter** — primeiro consumer real (Kafka ingest → normalizer)
