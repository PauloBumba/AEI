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

## 9. Orquestração do pipeline — quem dispara, quem processa, quem espera

### 9.1 O Scheduler (não é "a plataforma que manda")

Um **worker orquestrador** decide *quando* cada coletor corre — nunca as plataformas:

```
Scheduler (cron + rate limits por plataforma)
   │  cria CollectionRun{platform, target, startedAt, correlationId}
   ├──► Coletor Facebook  ──► Kafka aei.social.facebook.v1
   ├──► Coletor TikTok   ──► Kafka aei.social.tiktok.v1
   ├──► Coletor YouTube  ──► Kafka aei.social.youtube.v1
   └──► Coletor X        ──► Kafka aei.social.x.v1
```

Regras do scheduler:
- **Rate limit por plataforma** — cada conector tem o seu ritmo (FB/YT mais permissivos; TikTok e X restritos — ver `SOCIAL_COLLECTION_SPEC.md`).
- **Janelas** — coleta noturna por defeito; janelas intensas na pré-campanha e campanha (entregas 7/8).
- **Retry com backoff** — falha transitória da API → re-tenta; falha permanente → `CollectionRun.status=failed` + alerta.
- **`requires_credentials`** — plataforma sem credencial fica `blocked`, não crasha o scheduler.

### 9.2 Pipeline em 5 estágios — cada estágio tem a sua fila

| Estágio | Transporte | Consumer group | Saída |
|---|---|---|---|
| 1. Coleta | Kafka `aei.social.*` | — (produtor) | evento raw |
| 2. Normalização | Kafka → consumer | `normalize-group` | `SocialPublication` (dedup por chave natural) |
| 3. Enriquecimento IA | RabbitMQ `aei.nlp.*` | `nlp-entities`, `nlp-sentiment`, `nlp-territory` | `PublicationEntityLink`, `ContentAnalysis`, `MentionTerritoryLink` |
| 4. Agregação | RabbitMQ `aei.analytics.aggregate` | `aggregate-group` | `AttentionMetric` (janelas rolantes) |
| 5. Publicação | — | read model | Redis/portal (só `published`) |

### 9.3 Porque as filas são obrigatórias (não opcionais)

- **Desacoplamento de ritmo**: coletor despeja 10k publicações de madrugada; a IA classifica devagar; a agregação corre por janela — cada estágio apanha o seu ritmo sem bloquear os outros.
- **Backpressure natural**: consumer lento → lag no grupo (visível no Kafbat) → broker retém → zero perda.
- **Isolamento de falhas**: mensagem envenenada vai para DLQ; o resto do fluxo continua.
- **Reprocessamento**: bug na normalização → replay do tópico; bug na agregação → re-executa a janela; dados já persistidos nunca se perdem.

### 9.4 Ordenação, idempotência e rastreio

- **Partição por plataforma** → ordem garantida dentro de cada conector.
- **`InboxMessage`** por consumer → reprocessamento não duplica.
- **`CollectionRun.correlationId`** → traça o caminho completo: coletor → evento → publicação → análise → métrica.
- **Escrita nunca direta**: coletor e workers só falam com brokers; só o worker de persistência escreve no Postgres (em lotes).

> **Resumo:** o scheduler decide *quando* coletar; as filas Kafka/RabbitMQ são os "elevadores" entre estágios — cada um anda à sua velocidade, nada se perde, e o portal só vê o resultado final já agregado e publicado.

## 10. Coordenação distribuída — locks e singletons com Redis

### 10.1 Onde o lock distribuído é mesmo necessário

Nem tudo precisa de lock — Kafka consumer groups já distribuem partições automaticamente. Lock Redis é para os casos que o broker **não** resolve:

| Caso | Problema sem lock | Solução |
|---|---|---|
| **Scheduler/Orquestrador** | 2 instâncias do scheduler → 2 `CollectionRun` duplicados da mesma plataforma | `SET aei:lock:scheduler:<platform> <runId> NX PX <ttl>` — só um corre de cada vez |
| **Agregador de janela** | 2 réplicas agregam a mesma janela → `AttentionMetric` duplicado | lock por `(scope, windowStart)` durante o cálculo |
| **Importação oficial** | 2 workers importam o mesmo CSV CNE → resultados duplicados | lock por `(electionId, sourceHash)` |
| **Publicação de previsão** | 2 runs publicam estimativas do mesmo modelo/janela | lock por `(modelId, window)` na transição `draft→published` |
| **Job único de manutenção** | backup, reindex pgvector, partição nova | lock global `aei:lock:maintenance` |

### 10.2 Como funciona (padrão)

```
SET aei:lock:<recurso> <ownerId> NX PX <ttl_ms>
  → OK: tens o lock → executas → DEL no fim (ou deixa expirar)
  → nil: outro worker tem → saltas ou esperas com retry/backoff
```

Regras:
- **TTL sempre** — se o dono morrer, o lock expira sozinho (nunca lock eterno).
- **Owner token** — o valor é um ID único; só o dono faz `DEL` (comparar antes de apagar — evita libertar lock alheio).
- **Idempotência por baixo** — o lock evita duplicação, mas a constraint única no Postgres (`PlatformId+ExternalContentId`, chave natural de resultados) é a última linha de defesa.
- **Fencing** — para jobs longos, guardar `fencingToken` (epoch) e validar antes de escrever.

### 10.3 O que NÃO precisa de lock Redis

| Já resolvido por | |
|---|---|
| Kafka consumer groups | distribuição de partições entre réplicas do mesmo consumer |
| RabbitMQ competing consumers | uma mensagem vai para um só consumidor |
| Constraints únicas Postgres | dedup final de publicações/resultados |
| `SELECT ... FOR UPDATE` / advisory locks | transações curtas dentro do próprio Postgres |

> **Resumo:** Redis lock = "só um por vez" para trabalho agendado/ Singleton (scheduler, agregador de janela, importação, publicação). Dentro do fluxo de mensagens, o broker já distribui — lock só onde há coordenação de *quando* e *quem*, não de *como*.

## 11. Concorrência na leitura — pesquisa, cache e "ao mesmo tempo"

### 11.1 Regra fundamental: leitura não precisa de lock

| Recurso | Concorrência |
|---|---|
| **PostgreSQL (SELECT)** | MVCC — milhares de leituras simultâneas sem lock; cada uma vê um snapshot consistente |
| **Redis (GET)** | single-threaded por comando mas processa ~100k ops/s; leituras concorrentes da mesma chave devolvem o mesmo valor — zero conflito |
| **HTTP/portal** | cada request independente; não partilham estado |

**Portanto:** 500 cidadãos a pesquisar ao mesmo tempo = 500 reads paralelos, nenhum lock. O lock só existe na **escrita** e nos **jobs singleton** (secção 10).

### 11.2 O único problema de leitura: cache stampede

Cenário: chave `aei:results:2022` expira → 200 requests chegam juntos → todos fazem miss → 200 queries iguais ao Postgres.

Soluções (por ordem de preferência):

1. **Request coalescing / lock por chave** — só o primeiro request popula o cache; os outros esperam ~ms e leem o valor já gravado:
   ```
   GET aei:results:2022 → miss?
     SET aei:lock:cache:results:2022 owner NX PX 2000
       sim → eu populo o cache → devolvo
       não → poll GET até aparecer (ou timeout → query direta)
   ```
2. **Stale-while-revalidate** — servir o valor expirado enquanto um worker refresca em background (melhor UX, mais complexo).
3. **TTL escalonado** — expirações com jitter (`ttl + random(0-10%)`) para não expirar tudo ao mesmo tempo.

### 11.3 Pesquisa (Research Desk) — concorrência real

Cada pergunta é uma sessão anónima independente:

```
User A pergunta "resultado 2022?" ──► ResearchSession A ──► LLM ──► resposta
User B pergunta "o que é CASA-CE?" ──► ResearchSession B ──► LLM ──► resposta
User C pergunta "previsão 2027"  ──► ResearchSession C ──► LLM ──► resposta
```

- **Sem lock entre sessões** — cada uma tem `AnonymousId`/`SessionId` próprio.
- **Rate limit por sessão** (`AnonymousUsageRecord`) — ex.: 10 queries/hora; abuso é bloqueado por sessão, não globalmente.
- **Gargalo real = LLM/Ollama** — serializa internamente ou usa fila de prioridade no RabbitMQ (`aei.research.query`); o banco quase não é tocado (só embeddings pgvector + leitura de citações).
- **Citações são leitura pura** — `ResearchCitation` aponta para registos já publicados; concorrência irrelevante.

### 11.4 Escrita concorrente nos mesmos dados (ex.: métricas)

Aqui sim há coordenação — já coberta na secção 10:

- **Agregador de janela** → lock `aei:lock:aggregate:<scope>:<window>` — só um worker agrega cada janela.
- **Contadores incrementais** → se um dia houver `UPDATE ... SET count = count + 1` concorrente, Postgres resolve com row lock curto; ou melhor, acumular em `AttentionMetric` por janela (insert, não update).
- **Dedup de publicação** → constraint única `(PlatformId, ExternalContentId)` — 2 consumers podem tentar inserir a mesma publicação; um ganha, o outro recebe violação → marca `IsDuplicate`.

### 11.5 Resumo da matriz concorrência

| Operação | Concorrente? | Mecanismo |
|---|---|---|
| Ler resultados/províncias | ✅ ilimitado | MVCC + Redis GET |
| Cache miss simultâneo | ⚠️ stampede | lock por chave ou coalescing |
| Research Desk (várias perguntas) | ✅ por sessão | rate limit, fila LLM |
| Agregar mesma janela | ❌ um de cada vez | lock Redis por janela |
| Importar mesmo ficheiro | ❌ um de cada vez | lock Redis por import |
| Publicar mesma previsão | ❌ um de cada vez | lock Redis por (model,window) |
| Inserir publicação duplicada | ⚠️ possível | constraint única resolve |

> **Resumo numa frase:** ler é sempre livre e paralelo; escrever no mesmo recurso é que precisa de fila+lock — e mesmo aí, quem decide "quem escreve" é o lock Redis, não a ordem de chegada.

## 12. Quando cada conector busca — escalonamento, não simultâneo

### 12.1 Resposta direta: NÃO é tudo ao mesmo tempo

O scheduler arranca cada `CollectionRun` em momentos diferentes, por plataforma e por alvo. Três mecanismos de escalonamento:

1. **Cron/janela por plataforma** — cada conector tem o seu horário:
   ```
   facebook    → a cada 15 min, 06h–23h (rate limit ~200 req/h)
   tiktok      → a cada 30 min, 08h–22h (API mais restrita)
   youtube     → a cada 60 min, 24h (quota diária generosa)
   x/twitter   → a cada 20 min, 06h–23h
   cne-import  → 1x/dia ou por evento (novo boletim publicado)
   ```
2. **Rate limit por plataforma** — o scheduler nunca dispara mais pedidos do que a API permite; o excedente fica na fila e é processado quando a janela abre.
3. **Prioridade e backpressure** — em pico pré-eleitoral pode subir a frequência; se o Kafka do TikTok estiver com lag alto, o scheduler **atrasa** esse conector em vez de forçar.

### 12.2 Como se parece na prática

```
06:00  scheduler dispara Facebook batch 1 ──► Kafka aei.social.facebook.v1
06:05  Facebook batch 2 (próxima página)    ──► Kafka (mesmo tópico, ordem preservada)
06:15  Facebook fecha run; scheduler agenda próximo ciclo
06:20  TikTok acorda (janela própria)       ──► Kafka aei.social.tiktok.v1
06:30  YouTube corre                        ──► Kafka aei.social.youtube.v1
       ... cada um no seu ritmo ...
23:00  todas as janelas fecham; runs ficam em CollectionRun p/ auditoria
```

### 12.3 E se dois correrem ao mesmo tempo por acidente?

- **Lock Redis** `aei:lock:scheduler:<platform>` impede runs duplicados da mesma plataforma.
- **Kafka por plataforma** — mesmo que Facebook e TikTok produzam ao mesmo tempo, vão para tópicos diferentes; nenhum interfere no outro.
- **Workers downstream** processam em paralelo — é para isso que existem consumer groups separados por estágio.

### 12.4 Resumo

| Pergunta | Resposta |
|---|---|
| Todos buscam ao mesmo tempo? | **Não** — cada um tem janela e rate limit próprios |
| E se a API estiver lenta? | Fila acumula; scheduler atrasa; zero perda |
| Pico pré-eleitoral? | Scheduler sobe frequência por plataforma, dentro do rate limit |
| Quem decide? | Scheduler + `CollectionRun` regista cada execução |

> **Regra:** o sistema nunca "persegue" as plataformas em tempo real — coleta em **janelas escalonadas** e o pipeline aguenta o atraso porque o broker retém tudo. Tempo real absoluto não é o objetivo; cobertura completa e ordenada é.

## 13. O processo completo — ponta a ponta e onde está o gargalo

### 13.1 O fluxo completo (do coletor ao cidadão)

```
┌─ ENTRADA ──────────────────────────────────────────────────────────┐
│ Scheduler → Coletor FB/TikTok/YT/X ──► Kafka aei.social.<plat>.v1  │
│ Import CNE/media ────────────────► RabbitMQ aei.ingest.*          │
└──────────────────────────────────┬────────────────────────────────┘
                                   ▼
┌─ PROCESSAMENTO ───────────────────────────────────────────────────┐
│ Normalização (dedup, hash, schema) → SocialPublication             │
│ Enriquecimento IA (entity-link, sentimento, território)            │
│   → ContentAnalysis + PublicationEntityLink                        │
│ Agregação por janela → AttentionMetric                             │
└──────────────────────────────────┬────────────────────────────────┘
                                   ▼
┌─ SAÍDA ───────────────────────────────────────────────────────────┐
│ Postgres (read model) → Redis cache → API → Portal/Sinais/Prev.   │
│ Research Desk: pergunta → sessão → LLM → resposta com citações     │
└────────────────────────────────────────────────────────────────────┘
```

### 13.2 Os gargalos — por ordem de severidade real

| # | Gargalo | Onde | Números medidos | Mitigação já definida |
|---|---|---|---|---|
| 1 | **LLM/Ollama (enriquecimento IA)** | Sentimento, entity-link, embeddings | ~1–10s por publicação dependendo do modelo | Fila dedicada `aei.nlp.*`; paralelizar por tipo; modelo pequeno local primeiro; batch onde possível |
| 2 | **Escrita Postgres unitária** | Normalização se gravar 1 a 1 | ~310 rows/s medido vs **72k rows/s em lote** | Regra: lotes de 500–1000 linhas por SaveChanges — **230× mais rápido** |
| 3 | **API externa das redes** | Coleta | Rate limits FB/TikTok/X — fora do nosso controlo | Janelas escalonadas + backpressure (secção 12) — o broker absorve o atraso |
| 4 | **Embeddings pgvector** | Research Desk | Search vetorial ~10–100ms por query | Índice HNSW; volume baixo (só documentos indexados, não publicações brutas) |
| 5 | **Cache stampede** | Leitura | Cold ~80–150ms vs warm ~2–4ms | Lock por chave / TTL com jitter (secção 11) |

### 13.3 O que NÃO é gargalo (verificado)

- **Kafka/RabbitMQ** — 100k msgs/dia = ~1 msg/s; brokers aguentam milhões/s. Folga total.
- **Leituras do portal** — Redis serve ~98%; p95 warm ~2–4ms medido.
- **Joins SQL** — ~1.8ms com dados seeded; read model evita joins ao vivo sobre publicações.
- **Coordenação** — locks Redis são operações de ~1ms, raras (só jobs singleton).

### 13.4 O elo mais fraco — honesto

**O pipeline inteiro pode encher se a IA não acompanhar.** Cenário: coletor traz 100k publicações/dia → normalização grava em minutos (lotes) → mas o Ollama classifica ~2–5k/hora → **lag de dias** no `aei.nlp.*`.

Isto é **by design aceitável**: o Kafka retém tudo, o `AttentionMetric` agrega só o que já foi enriquecido, e o dashboard mostra `CollectionRun`/`InboxMessage` com o lag visível. Mas a decisão de capacidade real é: **quantas GPUs/CPU para o Ollama** — essa é a pergunta que define se o sistema aguenta o volume de 2027.

> **Resumo:** o banco e as filas têm folga enorme; o gargalo é a **IA local** — e a arquitetura já está preparada para isso (filas isoladas, lag visível, agregação incremental). O número que falta medir é: publicações/dia esperadas × throughput do modelo de sentimento escolhido.

## 14. Agendamento — Hangfire (decisão)

**Decisão:** Hangfire.AspNetCore + Hangfire.PostgreSql, correndo dentro da API, storage no próprio PostgreSQL (schema `hangfire.*` — 11 tabelas próprias, visíveis no Adminer).

**Painel:** `http://localhost:5000/hangfire` — jobs, retries, histórico, métricas (Running/Succeeded/Failed/Enqueued).

### Divisão de responsabilidades (final)

| Ferramenta | Papel |
|---|---|
| **Hangfire** | Orquestração: cron por plataforma, `CollectionRun`, agregação de janelas, manutenção, retries com backoff |
| **Kafka** | Streaming de eventos sociais por plataforma (throughput, replay, ordenação) |
| **RabbitMQ** | Filas de trabalho por estágio (ingest, nlp, embed, territory, aggregate, predict) |
| **Redis** | Cache de leitura + locks distribuidos + rate limit do LLM |
| **Postgres** | Fonte de verdade (domínio) + storage do Hangfire |

### Jobs planeados (RecurringJob)

```
coleta-facebook    */15 6-23 * * *    coleta-tiktok   */30 8-22 * * *
coleta-youtube     0 * * * *          coleta-x        */20 6-23 * * *
agrega-janelas     */5 * * * *        refresh-caches  */10 * * * *
maintenance        0 3 * * *          cne-import      por evento
```

Cada job Hangfire cria um `CollectionRun` (correlationId) → o trabalho pesado vai para o broker; o Hangfire só **dispara e vigia**, não processa dados.
