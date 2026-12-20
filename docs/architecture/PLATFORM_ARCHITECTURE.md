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

## 6. O que falta definir antes de codar

- Versão exata do .NET (8 vs 9 LTS)
- ORM: EF Core vs. Dapper vs. SQL direto para migrations
- Estratégia de migrations (EF Core Migrations vs. DbUp vs. SQL versionado)
- Autenticação admin: ASP.NET Identity vs. JWT próprio + tabela AdminUser
- Estratégia de cache Redis (o que cachear, TTLs)
- Modelo de IA do RAG (golden dataset decide)
