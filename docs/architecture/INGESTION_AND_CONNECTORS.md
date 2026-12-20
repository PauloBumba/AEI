# AEI — Arquitetura de ingestão, conectores e performance

> Análise de **como os dados entram e saem** — decisão de arquitetura, não implementação.
> Números medidos em `PERFORMANCE_BASELINE.md` (stack real: PostgreSQL 17, Redis, Kafka 3.9, RabbitMQ, API .NET 10).
> Alinhado com a abordagem DDD/CQRS do projeto (agregados, write model ≠ read model, Identity por roles).

## 1. O problema central: escrita ≠ leitura

O AEI tem **dois ritmos diferentes** que nunca se misturam:

| | Escrita (ingestão) | Leitura (portal) |
|---|---|---|
| Volume | alto e contínuo (publicações, documentos) | baixo e esparso (humanos) |
| Padrão | lotes, assíncrono, tolera latência | interativo, exige <100 ms |
| Fonte | conectores externos (APIs, CNE, media) | PostgreSQL + Redis cache |
| Consistência | eventual (dedup, ordenação por partição) | forte o suficiente para publicar |

**Princípio:** o caminho de escrita nunca bloqueia o caminho de leitura. Kafka/RabbitMQ são o amortecedor entre eles.

## 2. Topologia por conector

Cada conector é um **produtor independente** — nunca escrevem direto no PostgreSQL:

```
Coletor Facebook ──┐
Coletor TikTok   ──┼──► Kafka aei.social.raw.v1 ──► Worker normalização ──► Postgres (lotes)
Coletor YouTube  ──┤         (particionado por plataforma)
Coletor X        ──┘
Import CNE       ──► RabbitMQ aei.ingest.* ──► Worker ingestão ──► Postgres
API pública      ──► (somente leitura: Postgres + Redis)
```

### Decisões por conector

| Conector | Transporte | Tópico/fila | Partição | Observabilidade |
|---|---|---|---|---|
| Redes sociais (4 coletores) | Kafka | `aei.social.<plataforma>.v1` | por plataforma | `CollectionRun` + offset |
| Importação oficial (CNE) | RabbitMQ | `aei.ingest.election` | por eleição | `SourceCollection` |
| Documentos/media | RabbitMQ | `aei.ingest.document` | por tipo | `Extraction` + `ValidationRecord` |
| Pesquisa/sondagens | RabbitMQ | `aei.ingest.poll` | — | `PollingSurvey` |
| Previsões (worker) | RabbitMQ | `aei.predict.run` | por modelo | `PredictionRun` |

**Porquê tópico por plataforma e não um só:** um conector com rate-limit ou falha (ex.: TikTok restrito) não afeta os outros; cada um escala independentemente; replay por plataforma é trivial.

## 3. Caminho de escrita — números medidos

Baseline real (`scripts/benchmark.sh`):

| Operação | Medido | Capacidade |
|---|---|---|
| Bulk insert 5.000 linhas (1 statement) | 69,9 ms | ~72.000 rows/s |
| Insert unitário via round-trip | ~3,2 ms | ~310 rows/s |
| Consumer Kafka típico | — | milhares msg/s |

**Conclusão de dimensionamento:**

- O **PostgreSQL é o gargalo**, não o Kafka — Kafka aguenta ordens de grandeza mais.
- 100 mil publicações/dia ≈ 1,2 msg/s em média — trivial. Picos de 10k/hora ainda OK.
- **Regra de ouro da ingestão:** sempre `AddRange` + `SaveChanges` por lote de **500–1000** linhas (ou `COPY` para volumes grandes). Nunca `SaveChanges` por linha — 3 ms × 100k = 5 min desperdiçados vs. ~1,4 s em lote.
- Backpressure natural: se o consumer não aguenta, o lag do consumer group cresce — visível no Kafbat — e o Kafka retém. Não se perde nada.

## 4. DDD na escrita — agregados e identidade

Respeitando a tua arquitetura (aggregate root, entity base, Identity roles):

| Agregado (write model) | O que entra por eventos | Transações |
|---|---|---|
| `SocialPublication` | `social.content.collected` → valida → dedup (`PlatformId+ExternalContentId`, `ContentHash`) → persiste | 1 agregado por mensagem; lote por transação |
| `OfficialResult` | `ingest.election.result` → valida proveniência → upsert por chave natural | idempotente por `(Election, TerritoryVersion, entidade, categoria)` |
| `SourceClaim` | `ingest.claim` → `VerificationStatus` nunca `verified` sem revisor | transição só via `ValidationRecord` |
| `PredictionRun` | `predict.run` → estimativas + cenários + input snapshot | atómico: run+estimates+scenarios na mesma tx |
| `ResearchAnswer` | `research.query` → citação **só** a registos existentes (`ResearchCitation.target_id` com FK real) | IA nunca inventa registo |

**Regras invioláveis já no modelo:**
- Toda entidade factual tem `SourceReference`/`VerificationStatus` — verificar antes de `published`.
- `AuditLog` escrito na **mesma transação** da mutação (via outbox pattern).
- Identity: `AdminUser`/`Role`/`Permission` — roles definem o que cada ator pode escrever (`results.write`, `sources.manage`...). Leitura pública nunca passa por Identity.

## 5. Caminho de leitura — cache e o que o frontend pede

Medido: cache Redis reduz ~98% da latência (146 ms → 2 ms cold→warm).

**O que o frontend realmente consome** (joins previstos):

| Pedido do frontend | Query | Tabelas |
|---|---|---|
| Página inicial | agregados cacheados | `AttentionMetric`, `Election`, `OfficialResult` |
| Resultados 2022 por província | join único indexado | `OfficialResult`+`Candidate`+`Party`+`Province` (~2 ms medido) |
| Perfil de candidato | agregado pré-calculado | `Candidate`+`AttentionMetric`+`PollingSurvey` |
| Sinais/previsões | read model | `PredictionEstimate`+`PredictionScenario`+`BacktestResult` |

**Regras de leitura:**
- Portal **só lê** `published` — filtro na query, nunca pós-filtro em memória.
- Agregados (`AttentionMetric`) pré-calculados por janela — nunca `GROUP BY` ao vivo sobre `SocialPublications` (essa tabela vai a 10⁵–10⁶ linhas; aí sim é o gargalo).
- Cache-aside com TTL por domínio: estático 30 min, resultados 5 min, sinais 1–5 min.
- `pg_stat_statements` ativo — qualquer query >50 ms em produção é investigada.

## 6. Confiabilidade do pipeline

| Mecanismo | Papel |
|---|---|
| **Outbox** (`OutboxMessage`) | evento escrito na mesma tx do negócio → relay publica no broker → sem "escreveu no banco mas perdeu a mensagem" |
| **Inbox** (`InboxMessage`) | dedup por `MessageId` → consumer pode reprocessar sem duplicar |
| **DLQ** | mensagem envenenada vai para dead-letter topic/fila + alerta — nunca bloqueia o fluxo |
| **`CollectionRun`** | cada execução de coletor regista itens/erros/correlação — o Kafbat mostra lag, a BD mostra resultado |
| **Retry com backoff** | exponencial, máx. N tentativas → DLQ |

## 7. Capacidade estimada (com números reais)

| Cenário | Volume | Gargalo | Veredito |
|---|---|---|---|
| Coleta social normal | ~100k pubs/dia | nenhum | tranquilo |
| Pico eleitoral (set–out 2027) | ~1M pubs/dia | ingestão em lote | OK com batches de 1k + consumer group paralelo por plataforma |
| Importação CNE | ~220 resultados × 21 províncias | trivial | instantâneo |
| Research Desk | dezenas queries/hora | LLM/Ollama (não o banco) | rate limit protege |
| Previsões | runs diárias | CPU do modelo | agendado, nunca no request |

## 8. O que ainda é decisão pendente

1. **Schema registry** (Avro/JSON Schema) para os eventos Kafka — recomendado antes de >3 tipos de evento.
2. **Particionamento físico** de `SocialPublications` por data — ativar quando passar ~10M linhas.
3. **Materialized views** para painéis territoriais quentes.
4. **pgvector** na imagem do Postgres — pendente para o Research Desk.
5. **Kubernetes** (ADR 0008) — só quando houver gatilhos de escala reais.

> **Resumo numa frase:** conectores escrevem em Kafka por plataforma, workers normalizam em lotes de ~1k para o Postgres, o portal lê só de read models cacheados no Redis — escrita e leitura nunca competem.
