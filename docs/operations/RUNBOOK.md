# AEI — Runbook Operacional

> Procedimentos operacionais do AEI: ambientes, arranque/paragem, saúde, backup/restauro, incidentes e checklist de homologação (Entrega 9).
> Estado atual: **infraestrutura de desenvolvimento apenas** (Docker Compose). Procedimentos de produção (Kubernetes) documentados em `DEPLOYMENT_ARCHITECTURE.md` e só aplicáveis quando aprovados.

## 1. Ambientes

| Ambiente | Como corre | Dados | Notas |
|---|---|---|---|
| Desenvolvimento | `docker compose up -d` + processos locais (.NET, Vite, uvicorn) | Volumes Docker locais | Ver `docs/development/SETUP.md` |
| Homologação | A definir na Entrega 9 | — | Critérios em `TESTING_STRATEGY.md` |
| Produção | Kubernetes (fases posteriores, ADR 0008) | — | Só com gatilhos de justificação |

## 2. Arranque e paragem (desenvolvimento)

```bash
# Subir infraestrutura
docker compose up -d          # postgres+postgis, kafka, rabbitmq, redis, minio, ollama

# API .NET (terminal próprio)
cd apps/backend && dotnet run --project AEI.Api        # :5000

# Frontend
cd apps/frontend/aei-web && npm run dev                # :5173

# Serviço IA
cd apps/ai && .venv/bin/uvicorn aei_ai_service.main:app --port 8000

# Coletor social (worker, fora da API)
cd apps/ai && .venv/bin/python -m aei_collectors run-once   # ou run-forever

# Parar
docker compose down          # -v apaga volumes (CUIDADO: perde dados)
```

## 3. Verificação de saúde

| Componente | Verificação |
|---|---|
| API | `GET /health` e `GET /api/status` |
| FastAPI | `GET /health` |
| PostgreSQL | health check do Compose + `AddNpgSql` na API |
| RabbitMQ | management UI `:15672` (dev) ou teste `POST /api/demo/publish` |
| Kafka | tópico `aei.demo.events` recebe evento demo |
| Redis/MinIO | health checks do Compose |

**Regra:** serviço sem health check verificado não está "no ar" — é configuração.

## 4. Backup e restauro

### PostgreSQL (dados estruturados — crítico)

```bash
# Backup
docker compose exec postgres pg_dump -U aei -Fc aei > backup_$(date +%F).dump

# Restauro (ambiente limpo)
docker compose exec -T postgres pg_restore -U aei -d aei --clean < backup.dump
```

- **Frequência (produção)**: diário + WAL archiving/PITR quando aprovado.
- **O que nunca fazer**: `docker compose down -v` em ambiente com dados reais.

### MinIO (documentos e payloads brutos)

```bash
# mc mirror ou replicação — definir na homologação
```

### Kafka

Logs retidos por período configurado — **não é backup**. Dados críticos vivem em PostgreSQL (Outbox + entidades); Kafka é transporte.

### Redis

**Nunca fonte de verdade** — cache apenas; perda = reprocessamento, não desastre.

## 5. Mensageria — operação

- Filas RabbitMQ: `aei.demo.tasks` (demo); filas de trabalho por tipo de tarefa (ver `MESSAGING_AND_RESILIENCE.md`).
- Tópicos Kafka: `aei.demo.events` (demo), `aei.social.*.v1` (Ent.7), `aei.dados_brutos` etc.
- DLQ: `aei.dlq.<fila>` — mensagens inválidas/falhadas; inspeção periódica obrigatória.
- Outbox: implementar em PostgreSQL antes de produção (nunca Redis como única garantia).

## 6. Incidentes — primeiros passos

| Sintoma | Verificar |
|---|---|
| API não responde | `docker compose ps`, logs `docker compose logs api/postgres`, `/health` |
| Filas acumulam | Consumers parados? Erros em `aei.dlq.*`? Métricas RabbitMQ |
| Kafka atrasado | Consumer groups, lag por partição, workers IA (GPU?) |
| Coleta falha em massa | Credenciais expiradas? Rate limits? `aei.social.collection.failed.v1` |
| Dados duplicados | Dedup por chave natural falhou? Verificar `ContentHash`/índices |

Escalação e severidades: a definir com observabilidade (OTel/Prometheus/Grafana — documentado, não implementado).

## 7. Checklist de homologação (Entrega 9)

- [ ] Todos os health checks verdes em ambiente limpo (do zero: `down -v` + `up`)
- [ ] Backup PostgreSQL testado com restauro efetivo (não só executado)
- [ ] Testes de carga nos pontos críticos (ingestão, agregação, pesquisa)
- [ ] DLQs vazias ou triadas; runbooks de reprocessamento testados
- [ ] Sem credenciais no repositório; `.env` fora do Git
- [ ] Observabilidade mínima ativa (métricas + logs)
- [ ] Dados de demonstração identificados como tal — nenhum dado real "inventado"

## 8. Dados e honestidade

- Dados eleitorais só entram com fonte + `SourceReference` + `verification_status`.
- Ausência de dado é reportada como ausência.
- Previsões sempre com incerteza e disclaimer (ver `PREDICTION_SPEC.md`).
