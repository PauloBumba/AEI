# Arquitetura do AEI

> **Alinhado com a especificação v1.2 + módulo 2027** (Fase 1, 2026-12-19). Substitui a versão anterior centrada em previsão via redes sociais.
> Modelo de domínio oficial: [../data/DOMAIN_MODEL.md](../data/DOMAIN_MODEL.md) (ADR 0010).

## Princípios

1. **Orientado a eventos quando necessário** — processamento assíncrono existe desde o início, mas Kafka só entra com necessidade comprovada (pós-MVP).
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

## Arquitetura alvo (pós-MVP)

A visão distribuída/paralela/resiliente em 8 domínios está aceite como direção (ADR 0002) e detalhada em [DISTRIBUTED_ARCHITECTURE.md](DISTRIBUTED_ARCHITECTURE.md). Ela governa a **evolução**: ingestão de fontes públicas, monitoramento de acontecimentos/declarações, atenção pública (menções) e inteligência territorial avançada — **sempre** com as regras anti-enviesamento da especificação.

## Fluxo de dados (MVP)

```
Fontes oficiais/documentos
   → [Admin/operator insere ou importa]
   → [Validação humana] → [PostgreSQL]
   → [API pública] → [Portal + Dashboards]
   → [Documentos → embeddings → pgvector] → [Research Desk RAG] → respostas com citações
```

## Pós-MVP (quandojustificado)

- Conectores de fontes públicas → Kafka (`aei.content.raw`) → workers → atenção pública/menções.
- Menções = `SourceClaim` com `territory_id` só quando localização verificável — nunca inferida.
- Nada de "previsão de vencedor" — o AEI não produz previsões próprias.

## Decisões pendentes

- Versão exata do .NET (validar no ambiente — spec diz "validar").
- RabbitMQ/MassTransit no MVP: só se houver tarefas assíncronas reais (processamento documental é o primeiro candidato).
- Modelo de IA do RAG (ver ADR 0005 revisto).
