# Arquitetura do AEI

> **Alinhado com a especificação v1.3** — plataforma de inteligência eleitoral **preditiva**: redes sociais como fonte primária de sinais + base histórica + previsões com incerteza (ADR 0009 reativado).
> Modelo de domínio oficial: [../data/DOMAIN_MODEL.md](../data/DOMAIN_MODEL.md) (ADR 0010).

## Princípios

1. **Orientado a eventos** — Kafka (stream) + RabbitMQ (filas) via MassTransit desde a fundação; ver `EVENT_DRIVEN_ARCHITECTURE.md`.
2. **Recolha separada de análise** — coletores nunca falam com a IA diretamente.
3. **IA substituível** — modelos atrás de interface própria; MVP usa RAG simples (Python/FastAPI + pgvector).
4. **Privacidade por desenho** — sem login público; anonimização; só dados públicos.
5. **Validável** — toda informação factual tem fonte, verificação e proveniência.

## Componentes (MVP)

| Componente | Tecnologia | Responsabilidade |
|---|---|---|
| API Backend | .NET (ASP.NET Core) | REST público `/api/public/*` + admin `/api/admin/*`, auth JWT admin, publicação, auditoria |
| Frontend | React + TypeScript + Vite | Portal público, dashboards, Research Desk, admin |
| Serviço de IA | Python + FastAPI | RAG, embeddings, extração documental, respostas com citações |
| BD principal | PostgreSQL + PostGIS + pgvector | Dados eleitorais, geo, vetores para RAG |
| Object storage | MinIO | Documentos originais, ficheiros |
| Cache/rate limit | Redis | Cache de consultas públicas, limites do Research Desk |
| Mensageria | RabbitMQ + MassTransit | Filas de tarefas (processamento documental, jobs) — se justificável no MVP |
| Orquestração local | Docker Compose | Ambiente reproduzível |
| Observabilidade | OpenTelemetry + Prometheus + Grafana | Logs, métricas, traces |

## Arquitetura oficial (v1.3)

A arquitetura distribuída/paralela/resiliente é a **arquitetura oficial** (ADR 0002), detalhada em [DISTRIBUTED_ARCHITECTURE.md](DISTRIBUTED_ARCHITECTURE.md), [EVENT_DRIVEN_ARCHITECTURE.md](EVENT_DRIVEN_ARCHITECTURE.md) e [PLATFORM_ARCHITECTURE.md](PLATFORM_ARCHITECTURE.md). Governa: ingestão de fontes públicas e redes sociais, monitoramento de acontecimentos/declarações, atenção pública e inteligência territorial — **sempre** com as regras anti-enviesamento da especificação (menções ≠ votos, localização ≠ autor, incerteza visível).

## Fluxo de dados (visão atual)

```
Fontes oficiais + redes sociais + documentos
   → [Coletores/conectores] → [Kafka aei.*] → [Workers] → [IA: entidades/sentimento/temas]
   → [PostgreSQL+pgvector] → [API pública] → [Portal + Sinais + Previsões + Research Desk]
   → [Motor preditivo] → estimativas com incerteza → /2027/previsoes
```

## Evolução (fases posteriores)

- Kubernetes/cluster multi-máquina (ADR 0008 — só com gatilhos de justificação).
- Detetor de bots/astroturfing (fase posterior, risco declarado no ADR 0009).
- Modelo estatístico completo (Camada 3) quando houver dados suficientes.
- Menções territoriais = `MentionTerritoryLink` só com evidência — localização de publicação ≠ localização do autor.
- Estimativas preditivas seguem o ADR 0009: camadas graduais, incerteza declarada, backtesting obrigatório; nunca "previsão de vencedor" como certeza.

## Decisões pendentes

- Versão exata do .NET (validar no ambiente — spec diz "validar").
- RabbitMQ/MassTransit no MVP: só se houver tarefas assíncronas reais (processamento documental é o primeiro candidato).
- Modelo de IA do RAG (ver ADR 0005 revisto).
