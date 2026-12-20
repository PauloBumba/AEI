# AEI — Setup local (Entrega 1)

## Pré-requisitos

- Docker + Docker Compose
- .NET SDK 10
- Node.js 22+
- Python 3.11+

## 1. Infraestrutura

```bash
cp .env.example .env
docker compose up -d          # postgres+postgis+pgvector, kafka, rabbitmq, redis, minio, ollama
docker compose ps             # verificar health checks
```

Portas de desenvolvimento:

| Serviço | Porta | Notas |
|---|---|---|
| PostgreSQL | 5432 | PostGIS + pgvector |
| Kafka | 9092 (interno), 9093 (host) | tópicos auto-criados |
| RabbitMQ | 5672 · 15672 (UI) | management só dev |
| Redis | 6379 | |
| MinIO | 9000 · 9001 (console) | |
| Ollama | 11434 | |

## 2. Backend .NET

```bash
cd apps/backend
dotnet run --project AEI.Api   # http://localhost:5000 (Swagger em /swagger)
```

Endpoints: `GET /health`, `GET /api/status`, `POST /api/demo/publish` (publica DemoTaskMessage no RabbitMQ → consumido por `aei.demo.tasks`).

## 3. Frontend React

```bash
cd apps/frontend/aei-web
npm install
npm run dev                    # http://localhost:5173 — página de status consulta a API
```

## 4. Serviço IA Python

```bash
cd apps/ai
python3 -m venv .venv && .venv/bin/pip install -e ".[test]"
.venv/bin/uvicorn aei_ai_service.main:app --reload --port 8000
.venv/bin/python -m pytest     # 3 testes
```

## 5. Contratos de eventos

`building-blocks/contracts/` — envelope JSON Schema + exemplos. Ver `contracts/README.md`.

## 6. Parar

```bash
docker compose down           # manter volumes
docker compose down -v        # apagar volumes (cuidado)
```

## Mensageria — MassTransit (Kafka + RabbitMQ)

Todo o código de mensageria usa **MassTransit** como abstração única:

- **RabbitMQ** (`MassTransit.RabbitMQ`): filas de tarefas — `aei.demo.tasks` → `DemoTaskConsumer`.
- **Kafka** (`MassTransit.Kafka`): stream de eventos — tópico `aei.demo.events`, consumer group `aei-demo-group` → `DemoEventConsumer`.
- `POST /api/demo/publish` publica nos **dois** brokers (task + event) com o mesmo `CorrelationId`.

Nenhum código usa clientes Kafka/RabbitMQ diretamente — só MassTransit + contratos em `building-blocks/contracts`.
