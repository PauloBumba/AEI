# AEI — Arquitetura Geral da Plataforma

> Visão consolidada de como os componentes se comunicam. Detalhes em `OVERVIEW.md`, `DDD_CQRS_CLEAN.md`, `USE_CASES.md`, `ERD.md`.

## 1. Visão de alto nível

```mermaid
flowchart TB
    subgraph Clientes
        PUB[Portal público - React]
        ADM[Admin - React /admin]
        AI[Research Desk - React /research]
    end

    subgraph Edge
        API[.NET API - ASP.NET Core]
        AIPY[Python FastAPI - IA/RAG]
    end

    subgraph Dados
        PG[(PostgreSQL + PostGIS + pgvector)]
        MINIO[(MinIO - objetos)]
        REDIS[(Redis - cache/fila)]
        RABBIT[(RabbitMQ - eventos)]
        OLLAMA[(Ollama - LLM local)]
    end

    subgraph Observabilidade
        OTEL[OpenTelemetry]
        PROM[Prometheus + Grafana]
    end

    PUB & ADM & AI --> API
    API --> AIPY
    API --> PG
    API --> MINIO
    API --> REDIS
    API --> RABBIT
    AIPY --> PG
    AIPY --> OLLAMA
    API & AIPY --> OTEL
    OTEL --> PROM
```

## 2. Fluxos de comunicação

| Fluxo | Caminho | Protocolo |
|---|---|---|
| Leitura pública | Browser → API → Postgres → JSON | HTTPS/REST |
| Escrita admin | Browser → API (JWT) → Postgres + AuditLog | HTTPS/REST |
| Research Desk | Browser → API → FastAPI → pgvector + LLM → citação → Browser | HTTPS/REST |
| Ingestão de documentos | Admin upload → API → MinIO → Worker → extração → embeddings → pgvector | REST + fila |
| Eventos (pós-MVP) | API/Worker → RabbitMQ → consumidores | AMQP |
| Observabilidade | todos → OTEL → Prometheus/Grafana | OTLP |

## 3. Decisões de arquitetura (resumo dos ADRs)

| ADR | Decisão | Estado |
|---|---|---|
| 0001 | Stack: .NET + React + Python; Kafka pós-MVP | Aceite |
| 0002 | Distribuído/paralelo (8 domínios) — pós-MVP | Aceite como direção |
| 0004 | PostgreSQL + PostGIS + pgvector + MinIO + Redis | Aceite |
| 0005 | IA = RAG simples primeiro; orquestração pós-MVP | Aceite |
| 0010 | Modelo de domínio (pessoa≠candidato≠cargo) | **Aceite — oficial** |
| 0009 | Modelo preditivo | **Suspenso** (AEI não prevê) |

## 4. Fronteiras do MVP

**Dentro do MVP:** monólito modular (.NET API + Worker + FastAPI IA), Postgres único, MinIO, Redis, RabbitMQ (só se justificado), Docker Compose local, portal público + admin + research.

**Fora do MVP:** Kubernetes (ADR 0008 adiado), microsserviços (ADR 0002 direção), Kafka, dados de redes sociais, previsão, notificações.

## 5. Requisitos não funcionais

- **Performance:** cache Redis para leitura pública; índices em territory/election/status
- **Segurança:** JWT admin + convites; rate limit público; validação de uploads; segredos fora do código
- **Privacidade:** sessão anónima no Research Desk; sem tracking de visitantes
- **Resiliência:** backups Postgres; versionamento impede perda de histórico
- **Observabilidade:** health checks, logs estruturados, métricas — base desde o início

## 6. Decisões técnicas — RESOLVIDAS (2026-12-19, v1.3)

| # | Decisão | Escolha | Justificativa |
|---|---|---|---|
| 1 | Versão .NET | **.NET 10 LTS** | Suporte até nov/2028; .NET 8 já fora de suporte (nov/2026) |
| 2 | ORM | **Entity Framework Core** | Produtividade, migrações, LINQ; Dapper só se hotspot futuro |
| 3 | Banco | **PostgreSQL + PostGIS + pgvector** | Fonte única: dados + geo + vetores RAG |
| 4 | Migrations | **EF Core Migrations** | Versionadas com o código; `db/migrations` para SQL crítico |
| 5 | Auth admin | **ASP.NET Core Identity** | Nativo, sem JWT caseiro; convites por token de Identity |
| 6 | Cache | **Redis — cache-aside** para leitura pública + rate limiting | TTLs curtos em endpoints quentes; invalidação por evento |
| 7 | Mensageria | **RabbitMQ + MassTransit — SIM, desde já** | Ingestão de publicações e análise IA são assíncronos por natureza (v1.3) |
| 8 | Modelo IA do RAG | **Pendente — golden dataset decide** | Default proposto: embeddings locais (bge-m3/e5) + Ollama LLM; avaliar qualidade antes de fixar |

## 7. O que isto significa para o monorepo (confirmado)

- `backend/` = solution .NET 10: `AEI.Domain`, `AEI.Application`, `AEI.Infrastructure`, `AEI.Api`, `AEI.Worker` (consumidores RabbitMQ: ingestão de publicações, análise de sinais, agregação)
- `ai-service/` = Python/FastAPI: RAG + classificadores de sinais (sentimento/entidades/temas)
- `frontend/` = SPA React+TS+Vite: portal público + `/admin` (Identity) + `/research`
- `db/` = EF Core Migrations + seed controlado
- `infra/` = docker-compose: postgres+postgis+pgvector, minio, redis, rabbitmq, ollama

**Próximo passo:** Entrega 1 — scaffolding do monorepo conforme `DDD_CQRS_CLEAN.md`.
