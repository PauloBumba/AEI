# ADR 0001 — Stack tecnológica e broker de eventos

- **Estado:** Aceite — **revisto em 2026-12-19 (v1.3)**: com a coleta de sinais como núcleo do produto preditivo, o papel do Kafka é **reaberto para avaliação na Entrega 1** — stream de eventos brutos (`dados_brutos`) com retenção/replay é candidato justificado pela alta frequência e múltiplos consumidores. RabbitMQ+MassTransit mantém-se para filas de trabalho tipadas (`pipeline_llm_queue`). Decisão final do broker de stream: **Entrega 1** — documentar prós/contras de Kafka vs. RabbitMQ-only com base no volume real esperado. IA = Python+FastAPI (RAG + análise de sinais) + executores (Ollama/vLLM/APIs). **Decisão adicional (2026-12-19): MassTransit é a abstração única de mensageria** — todos os consumers/publishers .NET usam MassTransit para Kafka (`MassTransit.Kafka`) e RabbitMQ (`MassTransit.RabbitMQ`); nenhum código usa clientes de broker diretamente.
- **Data:** 2026-12-19 (rev. 2026-12-19)
- **Decisores:** Paulo (pendente)

## Contexto

O AEI precisa recolher dados de redes sociais, processá-los com IA e servir um dashboard. É um sistema orientado a eventos, com pipelines assíncronos e necessidade de escalabilidade moderada.

## Proposta

| Camada | Escolha | Alternativas consideradas |
|---|---|---|
| Backend/API | .NET 8+ ASP.NET Core | Node.js, Python FastAPI |
| Workers/mensageria | MassTransit sobre RabbitMQ | Hangfire, filas nativas |
| Stream de eventos | Kafka | RabbitMQ apenas, Azure Event Hubs |
| Cache | Redis | Memcached |
| BD relacional | PostgreSQL | SQL Server, MongoDB |
| Object storage | MinIO | S3, filesystem |
| IA | Python + Ollama | APIs externas (OpenAI, etc.) |
| Frontend | React + TypeScript + Vite | Next.js, Vue |
| Orquestração local | Docker Compose | Kubernetes (prematuro) |

Justificação inicial: o código-base InfraControl já é .NET/React, o que reduz curva de reutilização; Kafka serve bem para streams de alta frequência de conteúdo; RabbitMQ/MassTransit é produtivo para filas de trabalho tipadas em .NET; Ollama mantém dados sensíveis on-premise.

## Consequências

- **Positivas:** ecossistema maduro, reutilização parcial do InfraControl, IA local preserva privacidade.
- **Negativas:** duas tecnologias de mensageria (Kafka + RabbitMQ) aumentam complexidade — pode simplificar-se para apenas uma; Ollama pode ter qualidade inferior a APIs externas para português de Angola; o backend do InfraControl nunca compilou neste ambiente (NuGet), o que é um risco a validar antes de reutilizar.

## Pendências antes de aprovar

- Confirmar se Kafka é mesmo necessário na fase inicial ou se RabbitMQ chega.
- Validar que o backend .NET compila (depende do bloqueio B3).
- Decidir estratégia de IA (B4).
