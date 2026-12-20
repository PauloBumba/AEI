# AEI — Observabilidade

> OpenTelemetry, Prometheus, Grafana e logs centralizados — ponta a ponta.

## 1. Stack

| Componente | Função |
|---|---|
| **OpenTelemetry** | Instrumentação: traces, métricas, logs padronizados |
| **Prometheus** | Coleta e armazenamento de métricas (séries temporais) |
| **Grafana** | Dashboards e alertas |
| **Loki (ou equivalente)** | Logs centralizados indexados por labels |
| **OTel Collector** | Recebe/exporta telemetria de todos os serviços |

## 2. O que instrumentar

### API .NET
- Latência/throughput por endpoint; erros 4xx/5xx.
- Chamadas a PostgreSQL, Redis, RabbitMQ, Kafka.
- Auth admin: logins, falhas, convites.

### Workers (Python/.NET)
- Lag de fila, mensagens processadas/falhadas/DLQ por tipo.
- Duração por tipo de tarefa; concorrência ativa.
- Chamadas a LLM/Ollama/vLLM/APIs externas: latência, tokens, custo, falhas.

### Kafka/RabbitMQ
- Consumer lag por grupo/fila; offsets; retenção.
- Taxa de produção/consumo por tópico.

### IA/ML
- Tempo de inferência por modelo; `model_version` em uso.
- Qualidade: confiança de classificação, cobertura de entidades.
- GPU: utilização, memória, filas de inferência.

### Infra
- PostgreSQL: conexões, queries lentas, tamanho.
- Redis: hit rate, memória.
- MinIO: objetos, storage.
- Host: CPU, memória, disco, rede.

## 3. Dashboards mínimos (Grafana)

- **Visão geral:** saúde dos serviços, filas, lag, erros.
- **Pipeline:** ingestão → processamento → IA → persistência (taxas por etapa).
- **IA:** latência/custo por modelo, falhas de provider, GPU.
- **Produto:** consultas públicas, Research Desk, uso de IA.
- **Alertas:** fila crescendo, DLQ não-vazia, provider em baixo, disco cheio, erro 5xx.

## 4. Correlação

- `correlation_id` do evento propagado nos traces — uma publicação rastreada do coletor ao dashboard.
- Logs estruturados com `event_id`, `correlation_id`, `source`, `model_version`.

## 5. Requisitos

- Instrumentação desde a Entrega 1 (health checks + logs estruturados).
- Métricas de fila e lag **antes** de prometer escala.
- Alertas configuráveis por tipo de falha.
