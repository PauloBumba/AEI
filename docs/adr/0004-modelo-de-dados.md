# ADR 0004 — Modelo de dados: PostgreSQL + PostGIS + pgvector

- **Estado:** Proposto — **revisto em 2026-12-19** (Fase 1): o modelo de **domínio** é agora o ADR 0010 (`docs/data/DOMAIN_MODEL.md`). Este ADR mantém-se apenas como decisão de **stack de dados** (PostgreSQL + PostGIS + pgvector + MinIO + Redis). O rascunho de esquema abaixo é histórico.
- **Data:** 2026-12-19
- **Decisores:** Paulo
- **Base:** rascunho em [../architecture/DOMAIN_AND_DATA.md](../architecture/DOMAIN_AND_DATA.md)

## Contexto

Precisamos persistir: dados eleitorais de referência, conteúdos recolhidos, sinais de IA, agregados e previsões. Requisitos: consultas temporais, geoespaciais (províncias), busca semântica (narrativas) e integridade referencial.

## Proposta

**Uma instância PostgreSQL com três extensões:**

| Extensão | Uso no AEI |
|---|---|
| PostgreSQL core | Tabelas relacionais: parties, provinces, elections, contents, signals, predictions |
| **PostGIS** | Geometrias de províncias/municípios; agregados territoriais; mapas de intensidade |
| **pgvector** | Embeddings de conteúdos → deteção de narrativas similares, dedup semântico, "o que se diz sobre X" |

**Justificativa:** evita três sistemas separados (PostGIS e pgvector são extensões, não produtos novos) — atende ao princípio "cada componente resolve um problema real" sem complexidade extra de operação.

### Decisões de esquema (propostas)

- `predictions` **append-only** — histórico completo para auditoria e scoring de acerto.
- `signals.model_version` + `pipeline_version` em tudo que a IA produz — reprocessamento e comparação.
- `author_hash` irreversível; nunca PII em claro.
- Particionamento mensal de `processed_contents` e `signals` quando volumes justificarem (>50M linhas).
- Retenção: processados para sempre; embeddings com TTL a definir; brutos só no Kafka (90 dias).

## Alternativas consideradas

- **MongoDB** para conteúdos: flexível mas perde joins com dados eleitorais e transações ACID das previsões.
- **Banco separado para vetores** (Pinecone, Qdrant): custo/complexidade sem vantagem na escala do AEI — pgvector chega.
- **PostgreSQL + TimescaleDB** para séries temporais: candidato se agregados diários crescerem muito — adiar.

## Consequências

- **Positivas:** um só sistema para relacional+geo+vetor; backups e transações unificados; equipe aprende uma tecnologia.
- **Negativas:** pgvector tem limites de performance vs. bancos vetoriais dedicados em escala grande — aceitável no piloto.
- Risco: embeddings de milhões de conteúdos exigem dimensionamento cuidadoso (HNSW index).

## Pendências

- DDL detalhado (migration inicial) — escrever antes de codar.
- Política de partição e retenção definitiva.
- Estratégia de backup (pg_dump + WAL) e DR — documentar runbook.
