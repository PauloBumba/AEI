# ADRs — Decisões de Arquitetura

Registo das decisões técnicas do AEI. Formato: uma decisão por ficheiro, `NNNN-titulo.md`, com contexto, decisão, consequências e estado.

## Índice

| ADR | Título | Estado |
|---|---|---|
| 0001 | Stack tecnológica e broker de eventos | Aceite — MassTransit único para Kafka+RabbitMQ |
| 0002 | Arquitetura distribuída, paralela e resiliente (8 camadas) | Aceite — arquitetura oficial |
| 0003 | Fontes de dados — redes sociais como fonte primária | Aceite (revisto v1.3) |
| 0004 | Modelo de dados: PostgreSQL + PostGIS + pgvector | Proposto — **substituído por ADR 0010** (mantido como nota de stack) |
| 0005 | IA distribuída: pipeline, modelos e recursos | Aceite (revisto v1.3) — RAG + análise de sinais |
| 0006 | Resiliência, consistência e degradação | Proposto |
| 0007 | Privacidade, ética e política editorial | Proposto |
| 0008 | Kubernetes: quando (e se) adotar | Adiado |
| 0009 | Modelo preditivo: metodologia de previsão | **Aceite** (reativado v1.3) — estimativas com incerteza |
| 0010 | **Modelo de domínio consolidado** | **Aceite** — fonte de verdade: `docs/data/DOMAIN_MODEL.md` |

## Notas de reconciliação (Fase 1, 2026-12-19)

- **ADR 0010** é agora a referência do modelo de dados; `docs/architecture/DOMAIN_AND_DATA.md` está marcado como parcialmente obsoleto.
- **ADR 0004** mantém-se apenas como nota sobre a stack PostgreSQL+PostGIS+pgvector; o modelo de domínio é o 0010.
- **ADR 0009** aceite: a spec v1.3 adota previsões com incerteza declarada — atenção digital nunca é apresentada como intenção de voto.
- **ADRs 0003/0005** revistos na v1.3: redes sociais são fonte primária (Entrega 7) e IA = RAG + análise de sinais (Entrega 8).
