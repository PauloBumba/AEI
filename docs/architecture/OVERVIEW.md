# Arquitetura do AEI (proposta)

> Status: **proposta em validação** — ainda não aprovada por ADR. Ver `../adr/`.

## Princípios

1. **Orientado a eventos** — dados fluem por filas; nenhum componente depende de chamadas síncronas entre si.
2. **Recolha separada de análise** — coletores nunca falam com a IA diretamente; há um pipeline de dados no meio.
3. **IA substituível** — a camada de modelos (Ollama, APIs externas) fica atrás de uma interface própria para permitir troca sem reescrever o pipeline.
4. **Privacidade por desenho** — anonimização no pipeline; só dados públicos são recolhidos.
5. **Validável** — cada previsão deve poder ser comparada com resultados oficiais.

## Componentes

| Componente | Tecnologia proposta | Responsabilidade |
|---|---|---|
| API Gateway / Backend | .NET 8+ (ASP.NET Core) | REST API, autenticação, agregação para o frontend |
| Workers de ingestão | .NET (MassTransit) | Consumir eventos de coleta, normalizar, persistir |
| Broker de eventos | Kafka (stream principal) + RabbitMQ (MassTransit, filas de trabalho) | Desacoplamento entre estágios |
| Cache / estado | Redis | Cache de consultas, deduplicação, estado de coletores |
| Base de dados | PostgreSQL | Dados eleitorais, conteúdos processados, análises, previsões |
| Object storage | MinIO | Snapshots, artefactos, exports, ficheiros grandes |
| Pipeline de IA | Python | Limpeza avançada, embeddings, sentimento, tópicos, scoring |
| Modelos de IA | Ollama (local) | LLMs para análise de texto em português |
| Frontend | React + TypeScript + Vite | Dashboard, mapas, séries temporais, relatórios |
| Observabilidade | A definir (OpenTelemetry + Grafana/Prometheus como candidato) | Logs, métricas, tracing |

## Fluxo de dados

```
[Coletor Facebook] ─┐
[Coletor X]        ─┼─► [Kafka: topic raw-content] ─► [Worker ingestão]
[Coletor TikTok]   ─┘                                    │
                                                        ▼
                                              [Limpeza + anonimização]
                                                        │
                                              [PostgreSQL: contents]
                                              [Redis: dedup/cache]
                                                        │
                                              [Kafka: topic cleaned-content]
                                                        │
                                              [Worker IA (Python/Ollama)]
                                              sentimento · tópicos · narrativas · scoring
                                                        │
                                              [PostgreSQL: analyses, predictions]
                                              [MinIO: exports/snapshots]
                                                        │
                                              [API .NET] ─► [Frontend React]
```

## Questões em aberto (a resolver por ADR)

- Kafka vs. RabbitMQ: qual é o papel de cada um? Proposta inicial: Kafka para streams de conteúdo, RabbitMQ para filas de trabalho dos workers via MassTransit. **Precisa de validação.**
- Como obter dados do Facebook em Angola dentro dos termos da Meta (aprovação B6 pendente).
- WhatsApp não tem API pública de leitura — fontes alternativas a avaliar.
- Onde corre a IA: Ollama local vs. APIs externas (custo, privacidade, qualidade em português de Angola).
- Como validar previsões sem resultados oficiais acessíveis (B5).
- Licença e termos de uso dos dados recolhidos.

## Não-objetivos (por agora)

- Prever resultados fora de Angola.
- Análise de dados privados ou grupos fechados do WhatsApp.
- Publicar previsões como facto — são estimativas com incerteza declarada.
