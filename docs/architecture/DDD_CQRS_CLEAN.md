# AEI — Arquitetura Interna: DDD + CQRS + Clean Architecture

> Como o monorepo será organizado **antes** de escrever código. Base: ADR 0001 (stack) + ADR 0010 (domínio) + `DOMAIN_MODEL.md`.

## 1. Princípios

- **Clean Architecture**: dependências apontam para dentro — Domínio não conhece Web, DB, IA ou mensageria.
- **DDD**: entidades ricas do domínio eleitoral (Person, Candidacy, ElectoralResult…), value objects (TerritoryVersion, VoteShare), agregados com invariantes.
- **CQRS**: separação comandos (escrita admin) de queries (leitura pública) — justificado pela assimetria: leitura pública massiva vs. escrita admin controlada.

## 2. Monorepo — estrutura proposta

```
AEI/
├── backend/
│   └── src/
│       ├── AEI.Domain/            # entidades, VOs, eventos, regras — zero deps externas
│       ├── AEI.Application/       # casos de uso (commands+queries), ports (interfaces)
│       ├── AEI.Infrastructure/    # EF Core, Postgres, MinIO, Redis, MassTransit
│       ├── AEI.Api/               # controllers ASP.NET, auth, rate limit, OpenAPI
│       └── AEI.Worker/            # consumidores RabbitMQ (ingestão, embeddings)
├── ai-service/                    # Python/FastAPI + pgvector + providers
├── frontend/
│   └── src/                       # React+TS+Vite (portal + /admin + /research)
├── db/
│   ├── migrations/                # SQL migrations versionadas
│   └── seed/                      # dados iniciais controlados
├── infra/
│   ├── docker-compose.yml         # postgres+postgis+pgvector, minio, redis, rabbitmq, ollama
│   └── prometheus|grafana|otel    # observabilidade (quando implementada)
└── docs/                          # esta documentação
```

## 3. DDD — mapeamento de bounded contexts

O domínio é grande; separar em **bounded contexts** (pode ser um deployable modular no MVP):

| Contexto | Agregados principais | Responsabilidade |
|---|---|---|
| **Electoral** | ElectionCycle, Election, Candidacy, ElectoralResult | Ciclos, candidaturas, resultados |
| **Territorial** | GeographicUnit, TerritoryVersion, TerritorialMapping | Geografia histórica versionada |
| **Knowledge** | Person, BiographySection, PoliticalPosition, PoliticalEvent, PublicStatement | Pessoas, biografias, eventos, declarações |
| **Documents** | Document, DocumentVersion, Extraction, Source | Arquivos, extração, fontes |
| **Parties** | PoliticalParty, Coalition, PartyHistory, PartySymbol | Partidos e coligações |
| **Claims** | SourceClaim, ValidationRecord | Proveniência e afirmações |
| **Research** | ResearchSession, ResearchQuery, ResearchAnswer, ResearchCitation | IA/pesquisa |
| **Governance** | AdminUser, Role, Permission, AuditLog, PublicationStatus | Acesso e auditoria |

> No MVP podem viver num único `AEI.Domain` com pastas por contexto — a separação física em serviços é pós-MVP (ADR 0002).

## 4. CQRS — onde aplicar

**Queries (leitura pública — otimizadas):**
- `GET /api/public/elections/{id}/results` → query otimizada com joins territoriais
- `GET /api/public/candidates/{slug}` → perfil agregado
- `GET /api/public/territories/{id}/dashboard` → painel territorial
- Pesquisa/Research Desk → queries específicas

**Commands (escrita admin — validados):**
- `ImportElectoralResult`, `PublishContent`, `VerifyClaim`, `CreateCandidacy`, `InviteAdmin`
- Todos geram `AuditLog` + eventos de domínio

**Justificação CQRS:** leitura pública tem volume e cache distintos da escrita admin; queries podem usar projections/read models (ex.: `CandidateProfileDto` pré-agregado) sem contaminar o modelo de escrita.

## 5. Clean Architecture — camadas e portas

```
┌─────────────────────────────────────────┐
│  AEI.Api / AEI.Worker  (interface)       │  Controllers, consumers
├─────────────────────────────────────────┤
│  AEI.Application  (casos de uso)         │  Commands/Queries handlers, ports
│   - depende de AEI.Domain                 │
├─────────────────────────────────────────┤
│  AEI.Infrastructure  (adapters)          │  EF Core, MinIO, RabbitMQ, Redis,
│   - implementa ports                      │  pgvector, providers IA
├─────────────────────────────────────────┤
│  AEI.Domain  (núcleo)                     │  Entities, VOs, domain events,
│   - zero dependências externas            │  invariantes, regras eleitorais
└─────────────────────────────────────────┘
```

**Portas (interfaces) críticas:**
- `IResultImportService`, `IContentPublicationService`, `ISourceFetchService`
- `IEmbeddingService`, `IRetrievalService` (pgvector), `ILLMProvider` (Ollama/outros)
- `IObjectStorage` (MinIO), `IEventBus` (MassTransit/RabbitMQ)
- `IAuditWriter`, `IAuthService` (JWT admin)

## 6. Regras de dependência (obrigatórias)

- `Domain` → nada externo (só tipos próprios)
- `Application` → `Domain` + interfaces (ports) — nunca `Infrastructure`
- `Infrastructure` → `Application` ports + `Domain` — implementa adapters
- `Api`/`Worker` → `Application` + `Infrastructure` (composition root)
- **Proibido:** Domain → EF Core; Api → DbContext direto; lógica de negócio em controllers

## 7. Estado e publicação (domain service)

Máquina de estados central (`PublicationStateMachine`):
```
draft → in_review → published → archived
                  ↘ rejected (com motivo)
```
Resultados têm máquina própria (`ResultVersionMachine`):
```
provisional → final | rectified(via supersedes)
```

## 8. Eventos de domínio (futuros — MassTransit)

`ResultPublished`, `ContentVerified`, `DocumentIngested`, `ClaimVerified`, `ResearchQueryAnswered` — no MVP podem ser logs/AuditLog; mensageria entra quando houver consumidores reais (ADR 0001).

## 9. O que isto significa para o monorepo

- `backend/` = solution .NET com os 5 projetos acima
- `ai-service/` = Python isolado (porta própria, contrato HTTP)
- `frontend/` = SPA única com rotas públicas + `/admin` protegidas
- `db/` = migrations SQL versionadas (EF Core ou SQL direto — decidir na Entrega 1)
- `infra/` = docker-compose local

**Próximo passo:** aprovar esta estrutura → então criar o monorepo (Entrega 1).
