# AEI — Arquitetura Orientada a Eventos (Event-Driven Architecture)

> Contratos de eventos, tópicos, correlação e pipeline. Complementa `PLATFORM_ARCHITECTURE.md` §2/§4 e `DISTRIBUTED_ARCHITECTURE.md`.

## 1. Pipeline canónico

```
Fontes públicas → Conectores/Coletores → Kafka (dados_brutos) → Ingestor
  → validação/normalização → persistência bruta → RabbitMQ (pipeline_llm_queue)
  → workers especializados → serviços de IA → persistência de resultados
  → indicadores e dashboards
```

## 2. Tópicos Kafka (event streaming)

| Tópico | Conteúdo | Particionamento | Retenção |
|---|---|---|---|
| `aei.dados_brutos` | Publicações/eventos coletados in-natura | por `source:external_id` | N dias (reprocessamento) |
| `aei.noticias` | Artigos/notícias de portais | por domínio fonte | N dias |
| `aei.redes_sociais` | Publicações de redes (FB/TikTok/YT/X) | por plataforma | N dias |
| `aei.documentos` | Documentos oficiais/partidários | por tipo | N dias |
| `aei.eventos` | Acontecimentos políticos datados | por ciclo | permanente (rebuild) |
| `aei.content.enriched` | Conteúdo já processado/classificado | por entidade | N dias |

**Regras:** chave de partição estável por fonte; consumer groups independentes (limpeza, IA, arquivo) leem o mesmo tópico sem bloquear; offsets commitados só após persistência confirmada.

## 3. Filas RabbitMQ (task queues)

| Fila | Tarefas | Consumidor |
|---|---|---|
| `aei.ingest.validate` | Validar/normalizar publicação | Worker data |
| `aei.nlp.entities` | Identificar entidades | Worker IA |
| `aei.nlp.sentiment` | Sentimento/posicionamento | Worker IA |
| `aei.nlp.topics` | Classificação temática | Worker IA |
| `aei.embed.index` | Embeddings + pgvector | Worker IA |
| `aei.territory.resolve` | Geolocalização fundamentada | Worker data |
| `aei.analytics.aggregate` | Agregação de atenção | Worker analytics |
| `aei.predict.run` | Execução de modelos preditivos | Worker analytics |

## 4. Contrato de evento (obrigatório em todos os tópicos/filas)

```json
{
  "event_id": "uuid",
  "event_type": "publication.collected | content.classified | ...",
  "event_version": "1.0",
  "occurred_at": "ISO-8601",
  "correlation_id": "uuid (rastreia fluxo completo)",
  "causation_id": "uuid (evento que originou)",
  "source": { "platform": "facebook", "external_id": "...", "url": "..." },
  "payload": { },
  "model_version": "... (quando IA)",
  "territory_confidence": "... (quando geolocalizado)"
}
```

- **Versionamento:** `event_version` semver; consumers ignoram versões desconhecidas (não quebram).
- **Correlação:** `correlation_id` propaga-se do coletor à persistência final — uma publicação pode ser rastreada fim-a-fim.
- **Idempotência:** consumidor deduplica por `event_id` (Inbox/Redis+Postgres).
- **Inválidos:** schema inválido → DLQ `aei.dlq.<fila>` + métrica + alerta; nunca bloquear a fila.

## 5. Política de reprocessamento

- Brutos retidos no Kafka permitem replay por período/tópico.
- Reprocessamento = novo `model_version` + novo `correlation_id` filho; resultados antigos preservados (append-only).
- Reprocessamento em lotes com rate limit — nunca reprocessar tudo de uma vez.

## 6. Garantias e limitações (honesto)

- **Kafka:** pelo menos uma vez por partição (consumer decide commit); ordenação só dentro da partição.
- **RabbitMQ:** ACK manual por consumidor; mensagens não-ACK voltam à fila.
- **Entre Kafka→RabbitMQ:** ponte via consumidor Kafka que publica tarefas no RabbitMQ após persistir estado — Outbox no PostgreSQL garante "gravou e publicou".
- **Sem exactly-once global** — garantir idempotência nos consumidores.
