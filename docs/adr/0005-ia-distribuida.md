# ADR 0005 — IA distribuída: pipeline de inferência, modelos e recursos

- **Estado:** Aceite (direção) — **revisto em 2026-12-19 (v1.3)**: a IA passa a ter dois papéis — (a) **RAG/pesquisa** (Python+FastAPI + pgvector, MVP) e (b) **análise de sinais** (sentimento, entidades, temas sobre publicações coletadas — parte do produto preditivo). A infraestrutura de inferência distribuída (filas, GPU pool, reprocessamento em escala) é fase posterior; no MVP a inferência corre local (Ollama) com `model_version` e reprocessamento por lotes. Ver ADR 0009 para o modelo preditivo.
- **Data:** 2026-12-19
- **Decisores:** Paulo
- **Base:** domínio 05 de [../architecture/DISTRIBUTED_ARCHITECTURE.md](../architecture/DISTRIBUTED_ARCHITECTURE.md)

## Contexto

A camada de IA é o coração do AEI: análise de sentimento, tópicos, entidades e intenção de voto sobre milhares de publicações por dia, com necessidade de rastreabilidade e reprocessamento quando modelos melhoram.

## Proposta

### Pipeline de inferência

```
Kafka (cleaned-content)
   ├─► fila ai.high  (conteúdo viral/noticioso)  ─┐
   └─► fila ai.normal (resto)                    ─┼─► inference workers
                                                  │      ├─ CPU: classificação leve
                                                  │      └─ GPU: embeddings/LLM (Ollama)
                                                  ▼
                                    Kafka (enriched) → agregação → previsões
```

### Decisões

1. **Modelos especializados por tarefa** — sentimento, extração de entidades, embeddings e resumo são modelos/versões diferentes, cada um com seu `model_version`.
2. **Inferência local primeiro (Ollama)** — privacidade e custo zero; APIs externas só quando o modelo local falhar numa tarefa específica (decisão por tarefa, registada).
3. **Um servidor de inferência no piloto**; escalar para pool quando lag de fila justificar — não antes.
4. **Limites por worker**: concorrência máxima, timeout por tarefa, circuit breaker → conteúdo não analisado vai para DLQ-reprocessamento, nunca se perde.
5. **Reprocessamento**: trocar modelo = bump `model_version` + re-enfileirar por lotes; resultados antigos preservados (append-only).
6. **Avaliação**: golden dataset rotulado manualmente (~500–1000 exemplos por tarefa); métricas por modelo; alerta de regressão.

## Questões abertas

- Quais modelos Ollama para português de Angola (sentimento com gírias, nomes de partidos)?
- GPU disponível? Se não, CPU aguenta o volume do piloto?
- Embeddings: dimensão e modelo (bge-m3, multilingual-e5)?
- Quando (se) usar API externa: custo por 1M tokens vs. qualidade.

## Consequências

- **Positivas:** rastreabilidade total (`model_version` em cada sinal); reprocessamento seguro; custos controlados.
- **Negativas:** Ollama local pode ter qualidade inferior para nuances do português angolano — mitigar com golden dataset e fallback externo aprovado.

## Pendências

- Escolher modelos candidatos e correr golden dataset — **primeira tarefa prática de IA do projeto**.
- Definir SLA de lag aceitável para filas de IA.
