# ADR 0006 — Resiliência, consistência e política de degradação

- **Estado:** Proposto
- **Data:** 2026-12-19
- **Decisores:** Paulo
- **Base:** domínio 06 de [../architecture/DISTRIBUTED_ARCHITECTURE.md](../architecture/DISTRIBUTED_ARCHITECTURE.md)

## Contexto

Sistema distribuído com Kafka, RabbitMQ, Redis, PostgreSQL e Ollama — cada um pode falhar. É preciso decidir explicitamente o que degrada, o que para e como se recupera, em vez de descobrir em produção.

## Proposta — matriz de degradação

| Componente em falha | Sistema faz | Recuperação |
|---|---|---|
| **Kafka** | Coletores acumulam buffer local (disco); consumidores pausam | Replay a partir do cursor/checkpoint |
| **RabbitMQ** | MassTransit retenta; Outbox acumula eventos não publicados | Publicação assim que voltar |
| **Redis** | Perde cache/dedup temporário — **degrada sem parar** | Reconstruir dedup do PostgreSQL; aceitar reprocessamento idempotente |
| **PostgreSQL** | Ingestão continua até encher buffers; API serve cache/último snapshot | WAL restore + replay de eventos Kafka |
| **Ollama/worker IA** | Fila acumula; circuit breaker → DLQ de IA para reprocessamento | Re-enfileirar quando modelo voltar |
| **Coletor** | Apenas essa fonte para; resto continua | Cursor retoma do último checkpoint |
| **Frontend/API** | API responde modo degradado (dados em cache, aviso) | Restart do serviço |

## Padrões transversais (obrigatórios em todo o código)

- **Idempotência**: todo consumidor regista `event_id`; duplicado = no-op.
- **Retry**: exponential backoff + jitter; máx. N tentativas → DLQ.
- **Timeout**: por chamada externa (APIs de redes, Ollama, BD).
- **Circuit breaker**: Polly (.NET) / equivalente Python — após X falhas, abre e vai para fallback.
- **Bulkhead**: filas separadas por prioridade — IA nunca afoga ingestão.
- **Outbox/Inbox**: ver ADR 0001/domínio 02 — escrita atómica estado+evento.

## Consistência

- **Forte** apenas dentro do PostgreSQL (transações locais).
- **Eventual** entre serviços — assumido e documentado; UI mostra "dados até HH:MM".
- **Sem transações distribuídas** (2PC/sagas) — complexidade desnecessária; compensação via reprocessamento.

## Coordenação distribuída

- Locks/leases apenas no Redis, e só onde estritamente necessário (ex.: agregador noturno único).
- Sem eleição de líder — workers são stateless e intercambiáveis.

## Critério de teste

Em staging: matar cada container aleatoriamente → sistema deve recuperar sem perda/corrupção. Parte do DoD da Fase 1.

## Pendências

- Definir thresholds concretos (lag de fila, tamanho de buffer local, TTL de DLQ).
- Runbook de DR (backup/restore PostgreSQL, MinIO).
- Política de reprocessamento em massa (janela, throttling).
