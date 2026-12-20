# AEI — Baseline de performance (latências medidas)

> Medido em 2026-12-19/20 no stack real: API .NET 10 + EF Core 10 + PostgreSQL 17/PostGIS + Redis + RabbitMQ + Kafka.
> Script reproduzível: `scripts/benchmark.sh`. **Regra do projeto: medir antes de otimizar.**

## 1. Resultados — INSERTs (PostgreSQL direto)

| Operação | Latência | Notas |
|---|---|---|
| 5.000 linhas num statement (`generate_series`) | **69,9 ms** (~72k rows/s) | bulk insert ideal para ingestão |
| 1.000 linhas num statement | 104 ms | inclui overhead de medição externa |
| Insert unitário (1 row) | **~3,2 ms** | round-trip completo por linha |
| `SELECT count(*)` em tabela | 1,6 ms | trivial |

**Implicação para ingestão (Entrega 7):** nunca inserir publicação a publicação via EF `SaveChanges` em loop — usar `AddRange` + um `SaveChanges` por lote, ou `COPY`/insert em massa. 3 ms/row × 100k publicações/dia = ~5 min de DB pura — OK, mas com EF muda para ~10–30 ms/row se mal feito.

## 2. Resultados — ENDPOINTS (50 requests cada)

| Endpoint | Cold (cache miss) | Warm avg | Warm p95 | Cache |
|---|---|---|---|---|
| `GET /api/status` | 11,3 ms | 1,1 ms | 1,3 ms | — |
| `GET /health` | 37,8 ms | 1,8 ms | 2,2 ms | — |
| `GET /api/provinces` | **146,2 ms** | 2,0 ms | 2,4 ms | Redis 30 min |
| `GET /api/elections` | 82,2 ms | 1,5 ms | 1,8 ms | Redis 30 min |
| `GET /api/social-platforms` | 19,4 ms | 1,7 ms | 1,8 ms | Redis 30 min |
| `GET /api/elections/2022/results` | **87,8 ms** | 3,4 ms | 4,1 ms | Redis 5 min |
| `GET /api/elections/2027/results` | 5,7 ms | 3,1 ms | 3,7 ms | Redis 5 min |

**Leitura:** o cache Redis elimina ~98% da latência nas rotas quentes (146→2 ms). O cold start inclui JIT + primeira query EF + serialização.

## 3. JOINS que alimentam o frontend (SQL direto)

| Query | Latência |
|---|---|
| results + candidate + party + election (2022, 8 linhas) | 1,77 ms |
| 21 províncias × results (LEFT JOIN + GROUP BY) | 1,64 ms |
| Plano do endpoint results (3 `Include`) | ~1,8 ms |

Com o volume atual (dezenas de linhas) tudo é sub-milissegundo a poucos ms. **Os joins não são o gargalo — nunca serão enquanto as tabelas de resultados tiverem milhares de linhas, não milhões.**

## 4. Riscos de N+1 — análise

| Padrão | Estado | Risco |
|---|---|---|
| `/api/elections/{year}/results` | `Include` eager (candidate→party, province) | ✅ sem N+1 — 1 query com JOINs |
| Lookup de election antes do cache | 1 query indexada extra | ⚠️ menor — poderia cachear o payload inteiro incl. 404 |
| Futuro: lista de publicações sociais com `EntityLink`/`ContentAnalysis` | **não implementado ainda** | ⚠️ **aqui mora o risco real** — coletores vão gerar 10⁴–10⁶ linhas; listagens públicas devem agregar (`AttentionMetric`), nunca listar publicações uma a uma |
| Futuro: painéis territoriais | agregações por província/município | ⚠️ usar agregados materializados, não JOIN em tempo real sobre `SocialPublications` |

## 5. Gargalos reais identificados (por ordem)

1. **Volume de `SocialPublications`** — ingestão e listagem. Mitigação: partição por data, agregados `AttentionMetric`, nunca expor publicações brutas no portal.
2. **Cold start / primeira query EF** — ~80–150 ms. Mitigação: warmup no arranque + cache (já feito).
3. **Agregações de atenção** (`GROUP BY` sobre publicações) — com volume, virar materialized view ou tabela pré-agregada.
4. **pgvector** — busca vetorial do Research Desk será o componente mais pesado; requer imagem com extensão (pendente).

## 6. O que NÃO precisa de otimização agora

- Número de tabelas (~62 previstas) — irrelevante para performance
- Joins do modelo eleitoral — dados pequenos e indexados
- Redis para dados quentes — já implementado e medido

## 6.1 Tempos por query dentro do PostgreSQL (pg_stat_statements)

Ativado via `shared_preload_libraries` no compose + `CREATE EXTENSION pg_stat_statements`.

```sql
SELECT calls, round(mean_exec_time::numeric,2) AS media_ms,
       round(max_exec_time::numeric,2) AS max_ms, left(query,70) AS query
FROM pg_stat_statements
WHERE query NOT LIKE '%pg_stat_statements%'
ORDER BY mean_exec_time DESC LIMIT 20;
```

> Prova real do efeito do cache: após requests repetidos, o Postgres regista
> quase zero queries novas — o Redis serve ~98% do tráfego.

## 7. Como reproduzir

```bash
POSTGRES_PORT=5433 docker compose up -d postgres redis
# API com ConnectionStrings__Postgres→5433, Kafka__BootstrapServers→9093
./scripts/benchmark.sh http://localhost:5000 50
```

> NOTA: o Redis local nesta máquina já ocupava `6379` — para o compose usar porta própria, `REDIS_PORT=6380 docker compose up -d redis` (mesmo padrão do `POSTGRES_PORT`).
