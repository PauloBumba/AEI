# 2026-12-19 — Arquitetura pré-código (casos de uso + DER + DDD/CQRS)

## O que foi feito

Antes de compor o monorepo, foram criados os documentos de arquitetura interna:

- `docs/architecture/USE_CASES.md` — diagrama de casos de uso (atores público/admin), fluxos detalhados UC-P01–P05 e UC-A01–A04, e 3 diagramas de sequência (consulta de resultados, publicação com validação, Research Desk).
- `docs/architecture/ERD.md` — DER completo do modelo de domínio (ADR 0010) em Mermaid, com cardinalidades, regras de integridade, entidade virtual `ENTITY_REF` e distinções críticas (Person≠Candidate≠Candidacy≠Mandate; TerritoryVersion≠GeographicUnit).
- `docs/architecture/DDD_CQRS_CLEAN.md` — estrutura proposta do monorepo, 8 bounded contexts, onde aplicar CQRS (queries públicas vs. commands admin), camadas Clean Architecture, portas e regras de dependência.
- `docs/architecture/PLATFORM_ARCHITECTURE.md` — visão geral da plataforma: diagrama de componentes, tabela de fluxos, decisões ADR consolidadas, fronteiras do MVP, NFRs e pendências técnicas a decidir.

## Estado

- Documentação de arquitetura interna **completa** para orientar a Entrega 1.
- Matriz de documentos atualizada — ARCHITECTURE agora consolidada em `PLATFORM_ARCHITECTURE.md`.
- Ainda **sem código** — aguardando aprovação para criar o monorepo.

## Próximo passo

Aprovação → Entrega 1 (Fundação): monorepo + Docker Compose + esqueleto backend/frontend + auth admin.
