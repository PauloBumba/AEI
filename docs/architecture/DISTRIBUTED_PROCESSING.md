# AEI — Processamento Paralelo e Distribuído

> Escalonamento, workers, concorrência e isolamento. Sem metas de throughput arbitrárias — medir com benchmarks.

## 1. Princípio

Paralelismo ≠ mais threads na mesma máquina. Cada tipo de tarefa é um **worker independente e escalável horizontalmente**. Mais instâncias conforme métricas (lag de fila, CPU, memória, latência, capacidade do modelo).

## 2. Workers por responsabilidade (filas independentes)

| Worker | Responsabilidade | Recurso dominante |
|---|---|---|
| Coleta/validação | ingestão, schemas, dedup | rede/CPU leve |
| Limpeza/normalização | texto, idioma, entidades base | CPU |
| Identificação de entidades | pessoas/partidos/candidatos | NLP/LLM |
| Classificação temática | assuntos | modelo leve |
| Sentimento/posicionamento | polaridade, tom | LLM/GPU |
| Extração de eventos | acontecimentos datados | LLM |
| Embeddings/indexação | vetores → pgvector | GPU/CPU |
| Análise territorial | geolocalização fundamentada | PostGIS/CPU |
| Analytics/predição | agregação, modelos, backtesting | CPU/GPU agendada |

## 3. Escalonamento horizontal

```
Carga baixa:  2 workers    Carga elevada: 6 workers
Worker 1 ─┐                Worker 1 ─┐
Worker 2 ─┘   → escala →   Worker 2 ─┤
                         Worker 3 ─┤
                         Worker 4 ─┤
                         Worker 5 ─┤
                         Worker 6 ─┘
```

- Réplicas por fila conforme backlog; não partilhar GPU entre filas pesadas sem limite.
- Em dev (Docker Compose): 1 instância por worker. Em produção: N réplicas por cluster.

## 4. Concorrência por tipo de tarefa

- Cada fila tem `prefetch`/`concurrency` próprios — **não** `1` global.
- Tarefas leves (limpeza): concorrência alta. Tarefas de IA (LLM/GPU): concorrência limitada pela capacidade real (ex.: GPU que aguenta 4 chamadas → limite ~4, não 100).
- Batch onde eficiente (embeddings, agregação); streaming onde necessário (ingestão).

## 5. Backpressure e controle

- Filas com `max-length`; produtores respeitam rate limits das fontes.
- Priorização: `high` (notícias oficiais, CNE) vs `normal` (redes sociais) vs `low` (backfill).
- Se IA satura → produtores reduzem ou enfileiram; nunca descartar silenciosamente.

## 6. Isolamento de falhas

- Worker em falha → mensagens voltam à fila (ACK manual) ou DLQ.
- Um tipo de worker pode cair sem afetar os outros (filas separadas).
- Circuit breaker em chamadas a LLM/GPU externos.

## 7. Limites de recursos

- GPU: um modelo por vez por GPU (ou batching controlado); fila dedicada.
- CPU/memória: limites por container/worker; workers pesados isolados.
- Particionamento Kafka por fonte garante ordem e paralelismo por chave.

## 8. Autoscaling

- Orientado por métricas: backlog da fila, lag do consumer group, CPU/memória.
- Em Docker Compose/K8s: réplicas ajustáveis; K8s HPA só quando produção justificar (ADR 0008).

## 9. Testes de carga e capacidade

- **Obrigatório antes de prometer escala:** benchmark com volume real (tamanho de mensagem, retenção, hardware, consumidores).
- Testar: ingestão pico, lag de fila, recuperação de worker, reprocessamento.
- Sem metas de "milhões msg/s" como requisito — medir e documentar o real.
