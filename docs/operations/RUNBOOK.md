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
# Subir infraestrutura (core: postgres+postgis, kafka, rabbitmq, redis)
docker compose up -d

# Opcionais (perfis — ver §3.1):
docker compose --profile tools up -d     # adminer :8082, kafbat UI :8080, redisinsight :5540
docker compose --profile storage up -d   # minio :9000/:9001 (requer docker login no Docker Hub)
docker compose --profile ai up -d        # ollama compose (só se NÃO houver ollama do host em :11434)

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

| Componente | Verificação | Estado (verificação runtime 2026-12-27) |
|---|---|---|
| API .NET | `GET /health` e `GET /api/status` | ✅ `:5000` |
| FastAPI (IA) | `GET /health` | ✅ `:8000` |
| PostgreSQL | health check do Compose + `AddNpgSql` na API | ✅ `:5433` (healthy) |
| RabbitMQ | management API `:15672` + `POST /api/demo/publish` | ✅ publish→consumer OK |
| Kafka | tópico `aei.demo.events` recebe evento demo (produce+consume) | ✅ API usa `localhost:9093` (listener host); em Docker usar `kafka:9092` |
| Redis | `redis-cli PING` (compose) / `:6380` | ✅ PONG |
| Adminer | `:8082` (perfil tools) | ✅ 200 |
| Kafbat UI | `:8080` (perfil tools) | ✅ 200 |
| RedisInsight | `:5540` (perfil tools) | ✅ 200 |
| Ollama | `GET :11434/api/tags` | ✅ instância do host (modelo `nomic-embed-text`); compose no perfil `ai` |
| MinIO | health check `mc ready local` | ⚠️ bloqueado: pull negado no Docker Hub sem `docker login` (perfil `storage`) |

**Regra:** serviço sem health check verificado não está "no ar" — é configuração.
Frontends: portal `:5173` ✅ · admin `:5174/admin/` ✅ (2026-12-27).

## 4. Backup e restauro

### Script padrão (código + dados)

```bash
scripts/backup.sh    # → /home/bumba/backups/aei_code_*.tar.gz + aei_db_*.dump (valida PGDMP + tar)
```

### PostgreSQL (dados estruturados — crítico)

```bash
# Backup
docker compose exec postgres pg_dump -U aei -Fc aei > backup_$(date +%F).dump

# Restauro (ambiente limpo)
docker compose exec -T postgres pg_restore -U aei -d aei --clean < backup.dump
```

- **Última verificação (2026-12-27)**: dump `aei_db_20261227_193228.dump` restaurado em `aei_restore_test` — 70 tabelas, `OfficialResults`=98, `SocialPublications`=270 (igual à origem); BD de teste removida.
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
