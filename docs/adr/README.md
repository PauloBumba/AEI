# ADRs — Decisões de Arquitetura

Registo das decisões técnicas do AEI. Formato: uma decisão por ficheiro, `NNNN-titulo.md`, com contexto, decisão, consequências e estado.

## Índice

| ADR | Título | Estado |
|---|---|---|
| 0001 | Stack tecnológica e broker de eventos | Proposto — revisto Fase 1 (Kafka pós-MVP; IA=FastAPI/RAG) |
| 0002 | Arquitetura distribuída, paralela e resiliente (8 domínios) | Aceite (direção — pós-MVP) |
| 0003 | Fontes de dados e viabilidade por rede | Proposto — reposicionado pós-MVP (atenção pública, não previsão) |
| 0004 | Modelo de dados: PostgreSQL + PostGIS + pgvector | Proposto — **substituído por ADR 0010** (mantido como nota de stack) |
| 0005 | IA distribuída: pipeline, modelos e recursos | Proposto — revisto (MVP = RAG simples; distribuído pós-MVP) |
| 0006 | Resiliência, consistência e degradação | Proposto |
| 0007 | Privacidade, ética e política editorial | Proposto |
| 0008 | Kubernetes: quando (e se) adotar | Adiado |
| 0009 | Modelo preditivo: metodologia de previsão | **Suspenso** — AEI não produz previsões próprias |
| 0010 | **Modelo de domínio consolidado** | **Aceite** — fonte de verdade: `docs/data/DOMAIN_MODEL.md` |

## Notas de reconciliação (Fase 1, 2026-12-19)

- **ADR 0010** é agora a referência do modelo de dados; `docs/architecture/DOMAIN_AND_DATA.md` está marcado como parcialmente obsoleto.
- **ADR 0004** mantém-se apenas como nota sobre a stack PostgreSQL+PostGIS+pgvector; o modelo de domínio é o 0010.
- **ADR 0009** suspenso: a spec v1.2 proíbe previsões próprias de vencedores.
- **ADRs 0003/0005** reposicionados: fontes de redes e IA distribuída são pós-MVP.
