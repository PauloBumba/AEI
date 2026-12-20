# AEI — Mensageria e Resiliência

> Responsabilidades de Kafka, RabbitMQ, MassTransit, Outbox/Inbox e políticas de falha. Detalhes de eventos em `EVENT_DRIVEN_ARCHITECTURE.md`.

## 1. Divisão de responsabilidades (regra de ouro)

| Tecnologia | Resolve | Não resolve |
|---|---|---|
| **Kafka** | Fluxo contínuo de eventos, retenção, replay, consumer groups | Tarefas individuais, ACK por tarefa |
| **RabbitMQ** | Distribuição de tarefas a workers (ACK, retry, DLQ, prioridades) | Stream/replay de eventos |
| **MassTransit** | **Abstração única de mensageria** — consumers/publishers tipados para Kafka (stream) e RabbitMQ (tasks); Outbox/Inbox, retry, middleware | Não é broker — Kafka e RabbitMQ são os motores |

> **Decisão (2026-12-19):** todo o código de mensageria usa **MassTransit** — tanto o transporte Kafka (`MassTransit.Kafka`, eventos/stream) como RabbitMQ (`MassTransit.RabbitMQ`, filas de tarefas). Nenhum código usa clientes Kafka/RabbitMQ diretamente. Contratos em `building-blocks/contracts`.
| **Redis** | Cache, locks, rate limit, dedup temporário | Persistência crítica de eventos |
| **PostgreSQL** | Fonte durável + Outbox transacional | — |

**Porquê os dois brokers:** ingestão é stream de alto volume com replay (Kafka); análise são tarefas unitárias com ACK/retry (RabbitMQ). Ex.: 50 mil publicações → Kafka → processador grava + publica tarefas → workers analisam em paralelo.

## 2. Outbox / Inbox (consistência)

- **Transactional Outbox:** serviço grava estado de negócio + evento outbox na **mesma transação PostgreSQL**; publisher envia ao broker depois → nunca "gravou mas não publicou".
- **Inbox:** consumidor regista `event_id` processado → deduplicação em reentregas.
- **Redis como apoio:** dedup cache com TTL para o caminho quente; **PostgreSQL é a garantia durável** — cache nunca é a única defesa.

## 3. Idempotência

- Toda tarefa tem `task_id`/`event_id` estável; consumidor verifica antes de executar efeito.
- Operações de escrita usam upsert por chave natural (`source+external_id`, `entity+territory+period`).

## 4. Retry, timeouts e circuit breaker

- **Retry:** backoff exponencial com jitter; tentativas máximas por tipo de tarefa.
- **Timeout:** por chamada a serviço externo/LLM (configurável; default conservador).
- **Circuit Breaker:** após N falhas consecutivas, abre e desvia (fallback ou DLQ-reprocessamento) — protege provedores externos e GPU.
- **DLQ:** `aei.dlq.<fila>` — mensagens não processáveis isoladas com motivo; reprocessamento manual/assistido.

## 5. Concorrência por tipo de tarefa (não global)

| Tipo | Limite orientativo | Justificação |
|---|---|---|
| Limpeza/validação | alto (CPU-bound) | tarefas leves |
| Classificação temas | médio | modelo leve |
| Sentimento/LLM | baixo (GPU/API limit) | recurso escasso |
| Embeddings | médio | batch eficiente |
| Analytics/predição | baixo | jobs pesados agendados |

> Valores são ponto de partida — ajustar por métricas de fila, CPU, memória, latência e capacidade do modelo. **Sem `PrefetchCount=1` global.**

## 6. Backpressure e filas

- Filas com limites de tamanho; producer respeita `Rate Limiting` das APIs de origem.
- Backpressure: se fila de IA satura, produtores reduzem ritmo ou priorizam (tarefas `high` vs `normal`).
- Filas separadas para tarefas leves vs. pesadas de IA — nunca misturar.

## 7. Falhas de provedores externos (LLM APIs)

- Fallback configurável: Ollama local → vLLM → API externa (ou vice-versa por tarefa).
- `model_version` + provider registados em cada resultado.
- Timeout + circuit breaker + fila de reprocessamento — nunca perder conteúdo por falha de API.

## 8. Garantias (declarar honestamente)

- **Kafka:** pelo menos uma vez por partição; ordenação só dentro da partição.
- **RabbitMQ:** ACK manual; não-ACK volta à fila.
- **Entre camadas:** Outbox garante publicação após commit; Inbox+idempotência absorvem duplicados.
- **Exactly-once global:** não garantido — design assume "pelo menos uma vez + idempotência".
