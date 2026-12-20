# AEI — Arquitetura de Deploy e Distribuição

> Do Docker Compose local à infraestrutura distribuída. Kubernetes só quando justificado (ADR 0008).

## 1. Princípio

Começar com **Docker Compose numa máquina** — serviços com contratos bem definidos e processamento paralelo testável. Evoluir para distribuição quando a carga justificar. Sem Kubernetes, Spark ou Elasticsearch sem necessidade e custo operacional demonstrados.

## 2. Desenvolvimento (Docker Compose)

```yaml
# infra/docker-compose.yml — serviços
postgres   # PostgreSQL + PostGIS + pgvector
minio      # objetos
grafana    # dashboards
ollama     # LLM local (CPU/GPU)
redis      # cache
# kafka     # entra na fase de ingestão (Entregas 2+)
# rabbitmq  # entra na Entrega 1 (workers)
# prometheus + otel-collector  # observabilidade
```

API .NET, workers Python e frontend correm como processos/containers no Compose.

## 3. Distribuição lógica (produção)

| Cluster | Componentes |
|---|---|
| **A — Aplicação** | API .NET, frontend React, admin, auth, gateway/reverse proxy |
| **B — Dados/mensageria** | Kafka, RabbitMQ, PostgreSQL, Redis, MinIO |
| **C — Processamento** | Workers Python: NLP, analytics, embeddings, ML |
| **D — IA** | Ollama/vLLM, GPU, modelos locais |
| **E — Observabilidade** | Prometheus, Grafana, OTel Collector, Loki, alertas |

Divisão lógica — em produção distribuem-se conforme orçamento/capacidade; não é obrigatório um servidor por cluster.

## 4. Evolução por fases

1. **Fundação** — monorepo + Compose (Postgres, Redis, RabbitMQ, MinIO, Ollama).
2. **Ingestão** — + Kafka no Compose; conectores autorizados.
3. **Processamento** — workers independentes com réplicas.
4. **Inteligência** — NLP/LLM/embeddings/analytics.
5. **Escala** — testes de carga, particionamento, escalonamento horizontal.
6. **Produção** — distribuição em servidores; **K8s só quando a operação justificar** (orquestração, autoscaling, multi-cluster).
7. **Previsão** — backtesting, calibração, estimativas 2027.

## 5. Kubernetes (ADR 0008)

**Adiado** — adoção condicionada a: (a) múltiplos nós reais, (b) necessidade de autoscaling/orquestração que o Compose não resolva, (c) orçamento operacional. Até lá, Docker Compose + systemd/process manager em servidores.

## 6. Observabilidade no deploy

- OpenTelemetry Collector central; Prometheus + Grafana; Loki (ou equivalente) para logs.
- Health checks por serviço; alertas de fila, lag, erro, GPU.
