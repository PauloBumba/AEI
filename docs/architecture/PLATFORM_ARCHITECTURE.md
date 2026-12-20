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

## 2. Fluxo canónico do pipeline (v1.3 — fluxo original recuperado)

Fluxo arquitetural acordado nas conversões de desenho — **estado honesto:** Kafka, RabbitMQ, Outbox e executores de IA são o **desenho alvo**; cada componente só entra em produção quando implementado e justificado (ver ADR 0001, 0002).

```mermaid
flowchart LR
    subgraph Fontes
        FB[Facebook] --- TT[TikTok] --- YT[YouTube] --- X[X]
        NW[Notícias/Internet] --- OFF[CNE/Oficial/Documentos]
    end

    subgraph Coleta
        CON[Conectores e coletores<br/>APIs e mecanismos autorizados]
    end

    K1[(Kafka<br/>dados_brutos)]
    ING[Ingestor e processamento<br/>normalização, identificação,<br/>filtragem, classificação]
    subgraph Domínio
        ARS[AnaliseRedeSocial<br/>publicações e informações analisadas]
    end
    PG1[(PostgreSQL + Outbox)]
    RAB[(RabbitMQ<br/>pipeline_llm_queue)]
    subgraph IA
        EX[Executores de IA<br/>vLLM · Ollama · APIs externas]
    end
    PG2[(PostgreSQL<br/>inteligência eleitoral)]

    FB & TT & YT & X & NW & OFF --> CON
    CON --> K1 --> ING --> ARS
    ARS --> PG1 --> RAB --> EX --> PG2
```

**Decisões de desenho a confirmar por fase:**
- **Kafka `dados_brutos`** — stream de eventos brutos com retenção/replay; justificado pela alta frequência e múltiplos consumidores (limpeza, IA, arquivo). Reavaliação no ADR 0001: com a coleta como núcleo do produto (v1.3), o Kafka passa a ser candidato sério — não mais "adiado" por defeito.
- **Domínio `AnaliseRedeSocial`** — organização das publicações analisadas (bounded context dos sinais — ver `DDD_CQRS_CLEAN.md`).
- **PostgreSQL + Outbox** — estado + evento na mesma transação; publisher envia ao broker depois (sem "gravou mas não publicou").
- **RabbitMQ `pipeline_llm_queue`** — filas de trabalho tipadas para os executores de IA.
- **Executores de IA** — vLLM, Ollama (local) e APIs externas; `model_version` em cada sinal.
- **Saída** — análises, indicadores, modelos preditivos, dashboards.

> **Regra de implementação:** nenhum componente entra em produção por constar neste diagrama — cada um precisa de justificativa, implementação e teste (princípio do ADR 0002).

## 3. Fluxos de comunicação

| Fluxo | Caminho | Protocolo |
|---|---|---|
| Leitura pública | Browser → API → Postgres → JSON | HTTPS/REST |
| Escrita admin | Browser → API (JWT) → Postgres + AuditLog | HTTPS/REST |
| Research Desk | Browser → API → FastAPI → pgvector + LLM → citação → Browser | HTTPS/REST |
| Ingestão de documentos | Admin upload → API → MinIO → Worker → extração → embeddings → pgvector | REST + fila |
| Eventos (pós-MVP) | API/Worker → RabbitMQ → consumidores | AMQP |
| Observabilidade | todos → OTEL → Prometheus/Grafana | OTLP |

## 4. Arquitetura oficial — Distributed Intelligence Architecture (v1.3)

> Aprovada em 2026-12-19. AEI = plataforma de inteligência eleitoral **orientada a eventos, distribuída e paralela**. Detalhes por domínio em `DISTRIBUTED_ARCHITECTURE.md`.

### 4.1 Visão em camadas

```
1. Fontes        Facebook · YouTube · TikTok · X · Notícias · Sites oficiais · Documentos · Pesquisas
2. Coleta        API Connectors · Scrapers autorizados · Python Collectors · Scheduler
3. Event Stream  Apache Kafka — tópicos: dados_brutos, noticias, redes_sociais, documentos, eventos
4. Processamento 4A Data: validação, limpeza, dedup, normalização, geolocalização fundamentada
                 4B AI: NLP, sentimento, tópicos, entidades, tendências
5. Orquestração  RabbitMQ + MassTransit — filas independentes, workers escaláveis, retry,
                 idempotência, controle de concorrência
6. Motores       6A AI Engine: Python/FastAPI/ML/LLM — Ollama, vLLM, APIs externas
                 6B Analytics Engine: estatística, séries temporais, modelos preditivos, backtesting
7. Persistência  PostgreSQL · PostGIS · pgvector · MinIO · Redis
8. Apresentação  Portal público · AI Research Desk · Dashboard eleitoral · Administração
+ Transversal    OpenTelemetry, Prometheus, Grafana, Loki, segurança, auditoria, monitoramento de filas
```

### 4.2 Responsabilidade de cada tecnologia (regra de ouro)

| Tecnologia | Papel | Não é |
|---|---|---|
| **Kafka** | Stream contínuo de eventos; retenção, replay, consumer groups | Não é BD transacional |
| **RabbitMQ** | Distribuição de tarefas a workers (ACK, retry, DLQ) | Não é stream |
| **MassTransit** | Abstração .NET: consumers, Outbox/Inbox, retry | Não é broker |
| **Redis** | Cache, locks, rate limit, dedup temporário | Não é persistência de eventos críticos |
| **PostgreSQL** | Fonte durável: negócio + Outbox | — |
| **PostGIS** | Inteligência territorial (21 províncias, municípios) | — |
| **pgvector** | Embeddings e pesquisa semântica (Research Desk) | — |
| **MinIO** | Objetos: PDFs, imagens, ficheiros originais | — |
| **Ollama/vLLM** | Inferência local (privacidade, custo zero) | — |
| **APIs externas** | Inferência externa quando local falha numa tarefa | — |
| **scikit-learn/XGBoost/PyTorch** | Modelos estatísticos e preditivos, backtesting | — |

**Porquê Kafka + RabbitMQ juntos:** Kafka resolve fluxo contínuo de eventos (ingestão, replay, múltiplos consumidores); RabbitMQ resolve distribuição de tarefas individuais (analisar publicação, gerar embedding, classificar notícia). Ex.: 50 mil publicações → Kafka → processador valida/grava → publica tarefas no RabbitMQ → workers analisam em paralelo sem bloquear a coleta.

### 4.3 Tipos de workers (filas independentes)

- Worker de limpeza e normalização
- Worker de identificação de candidatos e partidos
- Worker de análise de sentimento
- Worker de classificação de assuntos
- Worker de extração de eventos
- Worker de embeddings e indexação
- Worker de análise estatística e preditiva

Cada fila tem **seu próprio limite de concorrência** — não fixar `PrefetchCount=1` global (protege GPU mas desperdiça tarefas leves). Paralelismo ≠ 100 chamadas simultâneas numa GPU que só aguenta 4.

### 4.4 Confiabilidade

| Mecanismo | Garantia |
|---|---|
| Outbox (PostgreSQL) | Estado + evento na mesma transação |
| Inbox | Reconhecer mensagens já processadas |
| Idempotência | Mesmo efeito não executa 2× |
| Retry + Circuit Breaker | Falhas temporárias vs. serviços em baixo |
| DLQ | Isola mensagens não processáveis |
| Rate Limiting | Respeita limites das APIs/provedores |

### 4.5 Distribuição lógica (produção)

- **Cluster A — Aplicação:** API .NET, frontend, admin, auth, gateway
- **Cluster B — Dados/mensageria:** Kafka, RabbitMQ, PostgreSQL, Redis, MinIO
- **Cluster C — Processamento:** workers Python (NLP, analytics, embeddings, ML)
- **Cluster D — IA:** Ollama/vLLM, GPU, modelos locais
- **Cluster E — Observabilidade:** Prometheus, Grafana, OTel Collector, Loki

Em dev: tudo em Docker Compose numa máquina. Em produção: distribuição conforme orçamento/capacidade.

## 5. Roadmap de implementação (fases)

1. **Fundação** — monorepo, .NET 10, React, Python, PostgreSQL, contratos de eventos.
2. **Ingestão** — conectores autorizados, Kafka, persistência bruta, deduplicação.
3. **Processamento** — RabbitMQ, MassTransit, workers independentes.
4. **Inteligência** — NLP, LLM, embeddings, análise territorial, modelos estatísticos.
5. **Escala** — testes de carga, filas, concorrência, particionamento, horizontal.
6. **Produção** — distribuição em servidores, K8s quando justificado, observabilidade, recuperação.
7. **Previsão eleitoral** — backtesting, calibração, estimativas 2027.

> Sem metas de "milhões msg/s" como requisito inicial — medir com testes reais.

## 6. Decisões técnicas — RESOLVIDAS (2026-12-19, v1.3)

| # | Decisão | Escolha | Justificativa |
|---|---|---|---|
| 1 | Versão .NET | **.NET 10 LTS** | Suporte até nov/2028 |
| 2 | ORM | **Entity Framework Core** | Produtividade, migrações, LINQ |
| 3 | Banco | **PostgreSQL + PostGIS + pgvector** | Fonte única: dados + geo + vetores |
| 4 | Migrations | **EF Core Migrations** | Versionadas com o código |
| 5 | Auth admin | **ASP.NET Core Identity** | Nativo, sem JWT caseiro |
| 6 | Cache | **Redis — cache-aside** + rate limiting | TTLs curtos; não é persistência crítica |
| 7 | Mensageria | **Kafka (stream) + RabbitMQ/MassTransit (tasks) + Outbox** | Híbrido justificado: fluxo de eventos vs. filas de trabalho |
| 8 | Modelo IA do RAG | **Pendente — golden dataset decide** | Default: embeddings locais + Ollama; avaliar antes de fixar |

## 7. O que isto significa para o monorepo (confirmado)

- `backend/` = solution .NET 10: `AEI.Domain`, `AEI.Application`, `AEI.Infrastructure`, `AEI.Api`, `AEI.Worker` (MassTransit consumers)
- `ai-service/` = Python/FastAPI: RAG + classificadores + analytics (scikit-learn/XGBoost)
- `workers/` = Python workers por tipo de tarefa (NLP, sentimento, embeddings, agregação)
- `frontend/` = SPA React+TS+Vite: portal público + `/admin` + `/research`
- `db/` = EF Core Migrations + seed
- `infra/` = docker-compose: postgres+postgis+pgvector, minio, redis, **kafka, rabbitmq**, ollama + observabilidade

**Próximo passo:** Entrega 1 — scaffolding do monorepo conforme `DDD_CQRS_CLEAN.md` + contratos de eventos.
