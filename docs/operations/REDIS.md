# Redis no AEI — tudo o que é possível (sem escrever código)

> Contentor `aei-redis` · host `localhost:6380` · dentro do Docker `aei-redis:6379`
> RedisInsight: `localhost:5540` → host `aei-redis`, porta `6379`, **sem password**

## 1. Configuração ativa (docker-compose)

| Diretiva | Valor | Para quê |
|---|---|---|
| `appendonly yes` + `everysec` | AOF | cada escrita vai para disco em 1s — cache sobrevive a restart |
| `save 900 1 / 300 10` | RDB | snapshot se ≥1 key mudar em 15min ou ≥10 em 5min |
| `maxmemory 256mb` | limite | proteção contra memory leak |
| `volatile-ttl` | eviction | quando encher, expulsa primeiro keys **com TTL** (cache); keys sem TTL (locks persistentes) ficam |
| `slowlog 10ms` | monitorização | regista queries >10ms — ver com `SLOWLOG GET 10` |
| `notify-keyspace-events AKE` | eventos | publica `__keyevent@0__:*` em cada set/expire/del — base para invalidação futura |

## 2. Estruturas de dados — o que cada uma serve no AEI

| Estrutura | Comando base | Uso no AEI |
|---|---|---|
| **String** | `SET/GET` | valores simples, flags, contadores |
| **Hash** | `HSET/HGETALL` | **o formato do nosso cache .NET** (`data`/`absexp`/`sldexp`) + perfis de entidades |
| **List** | `LPUSH/RPOP/BLPOP` | filas simples FIFO (alternativa leve a RabbitMQ para tarefas pequenas) |
| **Set** | `SADD/SMEMBERS` | dedup (`SADD aei:seen:<hash>` → 0=duplicado), tags, "quem segue quem" |
| **Sorted Set** | `ZADD/ZRANGE` | **leaderboards**: trending topics, candidatos por menções, ranking de fontes — `ZINCRBY` incrementa score |
| **Stream** | `XADD/XREAD` | log de eventos tipo Kafka-lite (append-only, consumer groups) |
| **Pub/Sub** | `PUBLISH/SUBSCRIBE` | push em tempo real para o portal (novo sinal, previsão atualizada) |

## 3. Casos de uso concretos sem código

### Leaderboards / trending (Sorted Set)
```
ZINCRBY aei:trend:topics 1 "economia"
ZINCRBY aei:trend:candidates 5 "candidato-id-7"
ZRANGE aei:trend:candidates 0 9 WITHSCORES   → top 10
```
Perfeito para "temas em alta" e "candidatos mais mencionados" no portal.

### Dedup rápido (Set)
```
SADD aei:dedup:pubs <contentHash>   → retorna 1 se novo, 0 se duplicado
EXPIRE aei:dedup:pubs 86400          → janela de dedup de 24h
```
Mais rápido que consultar Postgres para duplicados óbvios.

### Contadores / rate limit (String + INCR)
```
INCR aei:rl:anon:<id>:hour
EXPIRE aei:rl:anon:<id>:hour 3600
```
Rate limit do Research Desk sem tabela `AnonymousUsageRecords` para o caminho quente.

### Locks distribuidos (String + NX + PX)
```
SET aei:lock:scheduler:facebook <runId> NX PX 60000
DEL aei:lock:scheduler:facebook        (só o dono)
```
Já documentado em INGESTION_AND_CONNECTORS.md secção 10.

### Filas leves (List + BLPOP)
```
LPUSH aei:queue:embeds <jobJson>
BLPOP aei:queue:embeds 30              → worker bloqueia à espera
```
Para tarefas pequenas onde RabbitMQ é overhead desnecessário.

### Pub/Sub tempo real
```
PUBLISH aei:events "previsao-2027-atualizada"
```
Frontend subscreve via SSE/WebSocket → atualiza dashboard sem polling.

### Cache semântico (sorted set por similaridade — manual)
```
ZADD aei:llm:cache:sem <score> <answerId>
```
(Para embeddings vetoriais a sério usa-se pgvector no Postgres ou RedisJSON+RediSearch.)

## 4. Comandos de inspeção (RedisInsight ou redis-cli)

```
DBSIZE                        → nº de keys
KEYS aei:*                    → lista (cuidado em produção, usar SCAN)
SCAN 0 MATCH aei:* COUNT 100  → iteração segura
TTL <key>                     → segundos até expirar
TYPE <key>                    → string|hash|list|set|zset|stream
HGETALL aei:provinces         → conteúdo do cache .NET
OBJECT ENCODING <key>         → ziplist|hashtable|intset...
MEMORY USAGE <key>            → bytes que a key ocupa
INFO memory                   → used_memory, fragmentation
INFO stats                    → hits/misses do cache (!)
SLOWLOG GET 10                → queries >10ms
MONITOR                       → ver TODOS os comandos em tempo real (debug)
```

**Métrica-chave**: `INFO stats` → `keyspace_hits` vs `keyspace_misses` — a taxa de acerto do cache (devia ser ~98% nas rotas quentes).

## 5. Módulos opcionais (não ativos — imagem base redis:7)

| Módulo | O que dá | Quando precisarmos |
|---|---|---|
| **RedisJSON** | documentos JSON com path queries | perfis de entidades aninhados |
| **RediSearch** | busca full-text + vetores dentro do Redis | alternativa ao pgvector |
| **RedisTimeSeries** | métricas temporais compactas | séries de AttentionMetric |
| **RedisBloom** | filtros de probabilidades (Bloom/Cuckoo) | dedup probabilístico de alto volume |

Para ativar: trocar imagem para `redis/redis-stack:latest` (traz todos) — decisão pendente, pgvector já cobre vetores no Postgres.

## 6. Persistência — o que acontece em crash/restart

```
Escrita → memória + AOF (todo segundo) + RDB (snapshots)
Restart → carrega AOF → keys voltam com TTLs intactos
```
Volume `aei-redis:/data` guarda tudo — `docker compose down` não perde dados (só `down -v` perde).

## 7. Limites e honestidade

- **Não é fonte de verdade** — se Redis perder dados, Postgres continua correto (cache é reconstruível)
- **volatile-ttl** pode expulsar locks se memória encher — com 256mb e volume atual, risco zero; monitorizar `INFO memory`
- **KEYS** em produção com muitas keys bloqueia — usar `SCAN`
- Sem password = só para dev/local; antes de produção → ACL users + `requirepass` ou Redis Cloud
