# AEI — Arquitetura de Dados

> Persistência e armazenamento. Complementa `DOMAIN_MODEL.md`, `ERD.md`, `GEOGRAPHY_STRATEGY.md`.

## 1. Papéis dos componentes (regra de ouro)

| Componente | Papel | Não é |
|---|---|---|
| **PostgreSQL** | Fonte principal: dados de negócio, transações, **Outbox** | — |
| **PostGIS** | Inteligência territorial: 21 províncias, municípios, limites, análises espaciais | — |
| **pgvector** | Embeddings e pesquisa semântica (Research Desk, memória) | — |
| **MinIO** | Objetos: PDFs, imagens, ficheiros originais | Não guarda registos relacionais |
| **Redis** | Cache, locks, rate limit, dedup temporário | **Não** é persistência de eventos críticos |
| **Kafka** | Buffer/retenção de eventos brutos; reprocessamento | Não é BD transacional |

## 2. PostgreSQL — fonte durável

- Dados estruturados: eleições, candidatos, partidos, publicações normalizadas, análises, resultados, modelos, auditoria.
- **Outbox/Inbox** persistidos aqui — garantia durável de "gravou e publicou".
- Versionamento: resultados append-only (provisional→final→rectified), `TerritoryVersion`, `model_version` em sinais.
- EF Core Migrations para schema; `db/migrations` para SQL crítico.

## 3. PostGIS — inteligência territorial

- `GeographicUnit` + `TerritoryVersion` com geometria e vigência.
- Resultados/sinais ligam à **versão territorial da época** — nunca à divisão atual sem correspondência.
- Análises espaciais por província/município; menções só com evidência territorial.

## 4. pgvector — busca vetorial

- Embeddings de documentos, publicações e registos para o Research Desk.
- Similaridade semântica; citações só de registos existentes.
- Modelo de embeddings: decisão pendente do golden dataset (bge-m3/multilingual-e5 candidatos).

## 5. MinIO — objetos

- Documentos originais, PDFs, imagens, ficheiros de mídia.
- `Document`/`DocumentVersion` referencia objetos MinIO; extração gera `DocumentExtraction`.
- Versionamento de objetos; acesso por URL assinada.

## 6. Redis — apoio temporário

- Cache de leitura pública (cache-aside, TTLs curtos).
- Locks distribuídos, rate limiting, dedup keys com expiração.
- **Nunca** única garantia de consistência — PostgreSQL é a fonte durável.

## 7. Decisão sobre Elasticsearch

**Adiado** — pgvector cobre a busca semântica atual; Elasticsearch só se a pesquisa textual exigir infraestrutura especializada (justificar custo operacional antes).

## 8. Princípio de não-duplicação

PostgreSQL é a fonte principal dos dados estruturados; MinIO guarda objetos; Redis é temporário; pgvector atende vetores; Kafka retém brutos. **Não duplicar tudo em vários bancos sem necessidade.**
