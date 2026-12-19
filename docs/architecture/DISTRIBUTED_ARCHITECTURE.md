# AEI — Documento Mestre de Arquitetura Distribuída

> Status: **proposta para discussão** — nenhuma decisão abaixo está aprovada; cada uma relevante deve virar um ADR em `../adr/`.
> Princípio orientador do projeto: o AEI é também um **laboratório prático de arquiteturas distribuídas e paralelas** — cada componente distribuído precisa resolver um problema real e ter justificativa arquitetural. Não instalamos Kafka, Kubernetes ou dezenas de serviços "para dizer que é distribuído".

## Visão: três objetivos

1. **Distribuído** — serviços e máquinas colaboram sem depender de um processo central único.
2. **Paralelo** — múltiplas tarefas simultâneas, respeitando hardware e dependências entre etapas.
3. **Resiliente** — falha de um componente não corrompe dados; trabalhos são recuperados.

## Mapa dos 8 domínios

```
01 Ingestão distribuída      → conectores, Kafka, captura, retenção
02 Mensageria/orquestração   → MassTransit, RabbitMQ, Outbox/Inbox
03 Processamento paralelo    → workers, concorrência, lotes, prioridades, backpressure
04 Dados distribuídos        → PostgreSQL, PostGIS, pgvector, Redis, MinIO
05 IA distribuída            → inferência, modelos, GPU, filas, avaliação
06 Resiliência/consistência  → falhas, idempotência, coordenação
07 Infra/escala              → containers, K8s, observabilidade, deploy
08 Segurança/governança      → identidade, permissões, auditoria, privacidade
```

---

## 01 — Ingestão distribuída

**Problema real:** múltiplas redes sociais, rate limits diferentes, volumes imprevisíveis, janelas de oportunidade (debates, comícios, notícias de última hora).

**Decisões a tomar:**
- Um **coletor por fonte** como processo independente (não threads dentro do backend) — cada rede tem SDK, auth e limites próprios.
- Interface comum `IContentSource` (já proposta em `DOMAIN_AND_DATA.md`).
- Publicação no Kafka topic `aei.content.raw` com chave = `source:external_id` (particionamento natural e deduplicação).
- **Retenção:** Kafka retém eventos brutos N dias (reprocessamento); PostgreSQL guarda versão processada para sempre.
- Coletor tem **cursor/checkpoint próprio** (Redis ou tabela `collector_state`) para retomar após falha.

**Escalabilidade:** coletores escalam horizontalmente por fonte/província/hashtag; partições Kafka por fonte.

**Questões em aberto:** como obter dados retroativos (histórico 2022) — scrapers, arquivos, APIs pagas?

## 02 — Mensageria e orquestração

**Dois brokers, papéis distintos** (a justificar — ver ADR 0001):

| Broker | Papel proposto | Justificativa |
|---|---|---|
| **Kafka** | Stream de eventos de conteúdo (`aei.content.raw`, `aei.content.enriched`) | Alta frequência, replay, retenção, múltiplos consumidores independentes (worker de limpeza, worker de IA, arquivo) |
| **RabbitMQ + MassTransit** | Filas de trabalho tipadas dos serviços .NET (`ingest`, `aggregate`, `notify`) | Contratos .NET tipados, retries, DLQ, Outbox/Inbox nativos do MassTransit |

**Padrões obrigatórios:**
- **Transactional Outbox**: serviço grava estado em PostgreSQL + evento na mesma transação; publisher envia ao broker depois. Evita "gravou no banco mas não publicou".
- **Inbox/Idempotência**: consumidor regista `event_id` processado; duplicados são descartados.
- **Dead Letter Queue** por fila, com política de retry (exponential backoff) antes de DLQ.
- **Contrato de eventos versionado** (schema registry ou convenção `event_type` + `version`).

## 03 — Processamento paralelo

**Pipeline de IA** (do enquadramento):

```
Entrada → [Worker A: Extração] → [Worker B: Normalização] → [Worker C: Classificação]
        → [Worker D: Entidades/temas] → [Agregação/validação] → Resultados
```

Cada estágio é uma fila independente — publicações fluem em paralelo; um estágio lento não bloqueia os anteriores (backpressure controlado pela fila).

**Decisões a tomar:**
- **Paralelismo de tarefas**: N workers por estágio, escala horizontal.
- **Paralelismo de dados**: partições Kafka por fonte/região; lotes de 100–500 conteúdos por mensagem.
- **Prioridades**: fila separada para conteúdo de alta repercussão (breaking news, debates) vs. fila normal.
- **Backpressure**: limites de prefetch por consumidor; alarme quando lag > threshold.
- **Controle de recursos**: limites de CPU/RAM por worker (cgroups no K8s); GPU apenas no worker de inferência.
- **Agendamento**: jobs noturnos de agregação e treino; jobs de coleta contínuos.

## 04 — Dados distribuídos

| Store | Papel | Notas |
|---|---|---|
| **PostgreSQL** | Fonte da verdade: eleições, resultados oficiais, conteúdos processados, sinais, previsões | Modelo em `DOMAIN_AND_DATA.md` |
| **PostGIS** | Análises territoriais: agregados por província/município, mapas de intensidade | Extensão do PostgreSQL — sem sistema novo |
| **pgvector** | Embeddings de conteúdos → pesquisa semântica, deteção de narrativas similares, dedup semântico | Mesma instância PostgreSQL |
| **Kafka** | Buffer/retenção de eventos brutos; reprocessamento histórico | Não é BD, mas é camada de dados |
| **Redis** | Cache, deduplicação, estado de coletores, locks de coordenação | Efémero — nada crítico só aqui |
| **MinIO** | Documentos originais, snapshots de dados, exports, artefactos de modelos | Object storage S3-compatível |

**Decisões a tomar:**
- **Particionamento**: `raw_contents`/`processed_contents` por mês ou por `source`; tabelas de referência pequenas sem partição.
- **Retenção**: brutos 90 dias no Kafka → expurgo; processados para sempre (anonimizados); embeddings com política própria.
- **Consistência**: forte dentro do PostgreSQL; eventual entre serviços via eventos (sinais chegam segundos/minutos depois do conteúdo).
- **Backup/DR**: pg_dump diário + WAL archiving; MinIO erasure coding; runbook de recuperação documentado.
- **Governança/proveniência**: toda linha de `signals`/`aggregates` regista `model_version`, `pipeline_version` e `event_id` de origem → rastreabilidade completa.

## 05 — IA distribuída

```
Kafka (cleaned) → [Fila IA: prioridade] → [Inference workers]
                                        ├─ modelos leves (classificação) — CPU
                                        └─ modelos pesados (embeddings, LLM) — GPU/Ollama
                                        → sinais → Kafka (enriched) → agregação
```

**Decisões a tomar:**
- **Um ou vários servidores de inferência**: começar com um (Ollama local); escalar para pool quando lag justificar.
- **Modelos especializados por tarefa**: classificador de sentimento ≠ extrator de entidades ≠ gerador de resumos — cada um no seu modelo/versão.
- **Filas com prioridades**: `ai.high` (conteúdo viral/noticioso) e `ai.normal`.
- **GPU local vs. externo**: Ollama local primeiro (privacidade, custo zero); APIs externas apenas para tarefas onde o modelo local falha — decisão por ADR.
- **Limites por worker**: max concorrência, timeout por tarefa, circuit breaker se o modelo cair.
- **Reprocessamento**: trocar `model_version` → re-enfileirar conteúdos por lote; resultados antigos ficam (append-only).
- **Avaliação**: conjunto de golden dataset rotulado manualmente; métricas por modelo (accuracy, F1); regressão detectada → alerta.

## 06 — Resiliência e consistência

| Falha | Comportamento proposto |
|---|---|
| Kafka cai | Coletores fazem buffer local (disco/Redis) e retomam do cursor; consumidores pausam |
| RabbitMQ cai | MassTransit faz retry persistente; produtores .NET usam Outbox para não perder |
| Redis cai | Perde cache/dedup temporária — aceitável; reconstruir a partir do PostgreSQL |
| PostgreSQL cai | Sistema degrada: ingestão continua até encher buffers; API responde dados em cache/estáticos |
| Ollama/GPU cai | Fila de IA acumula (Kafka retém); circuit breaker desvia para fallback (API externa ou registo para reprocessamento) |
| Worker morre | Mensagem volta à fila (ack timeout); idempotência garante que reprocessar é seguro |

**Padrões:** retry com exponential backoff + jitter; timeout por chamada; circuit breaker (Polly no .NET); bulkhead (filas separadas por prioridade — IA não afoga ingestão); idempotência em todo consumidor (`event_id`); coordenação via locks no Redis só onde estritamente necessário (ex.: um único agregador noturno).

## 07 — Infraestrutura e escalabilidade

- **Fase inicial**: Docker Compose num único servidor — suficiente para desenvolvimento e piloto.
- **Kubernetes**: só quando houver ≥2 máquinas ou necessidade real de auto-scaling — decisão adiada por ADR.
- **Service discovery**: DNS do Docker Compose → depois K8s Service.
- **Observabilidade**: OpenTelemetry (traces), Prometheus (métricas: lag de filas, throughput, latência de inferência), Grafana (dashboards), logs centralizados.
- **Health checks**: `/health` por serviço; readiness vs. liveness.
- **CI/CD**: GitHub Actions — build, testes, scan; deploy por ambiente.
- **Testes de resiliência**: Chaos-lite — matar containers em staging e verificar recuperação (parte do DoD da Fase 1/2).

## 08 — Segurança e governança

- **Identidade**: API com autenticação (JWT); serviço-a-serviço sem auth externa na fase inicial (rede interna), mTLS quando exposto.
- **Autorização**: roles — admin, editor, leitor público.
- **Privacidade**: `author_hash` irreversível; nunca texto de autor identificável persistido além do necessário; DPA/termos por fonte.
- **Auditoria**: toda emissão de previsão regista modelo, config, inputs agregados, timestamp — publicável como "metodologia".
- **Proveniência**: cada número no dashboard tem `event_id`/`aggregate_id` rastreável até à publicação original.
- **Governança de dados**: classificação (público, interno, sensível); retenção por classe; exportação LGPD-equivalente angolana a definir.

---

## Roadmap arquitetural (ordem de decisões)

| # | Decisão | ADR | Bloqueia |
|---|---|---|---|
| 1 | Stack + broker (Kafka vs. RabbitMQ) | 0001 (proposto) | tudo |
| 2 | Fontes de dados e viabilidade legal | pendente | Fase 2 |
| 3 | Modelo de dados (ver `DOMAIN_AND_DATA.md`) | pendente | Fase 1 |
| 4 | Estratégia de IA: modelos, GPU, filas | pendente | Fase 3 |
| 5 | Política de resiliência (o que degrada, o que para) | pendente | Fase 2 |
| 6 | Privacidade e política editorial | pendente | Fase 2 |
| 7 | Kubernetes: quando e se | pendente | Fase 7 |

## Critério de sucesso arquitetural

O AEI está bem arquitetado quando: (a) cada componente distribuído justifica-se por um problema real; (b) matar qualquer container em staging não perde nem corrompe dados; (c) uma nova fonte de dados = novo conector + novo tópico, sem tocar no resto; (d) trocar um modelo de IA = mudar `model_version`, sem mudar pipeline.
