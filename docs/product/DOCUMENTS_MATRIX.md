# AEI — Matriz de Documentos Oficiais

> Exigidos pela `FUNCTIONAL_SPECIFICATION.md` v1.2 §12. Estado em 2026-12-19.

| Documento | Finalidade | Existe? | Estado | Dependências | Prioridade | Responsável |
|---|---|---|---|---|---|---|
| README.md | Identidade e entrada | ✅ | Atualizado (foco 2027 pendente de revisão fina) | — | P0 | — |
| PROJECT_STATUS.md | Estado real | ✅ | Atualizado | — | P0 | — |
| PRODUCT_VISION.md | Visão | ✅ | v1.2 alinhada | — | P0 | — |
| PRODUCT_MASTER.md | Documento central | ✅ | Atualizado | spec, 2027 | P0 | — |
| FUNCTIONAL_SPECIFICATION.md | Spec funcional | ✅ | v1.2 | — | P0 | — |
| ELECTION_2027_SPEC.md | Módulo 2027 | ✅ | Criado | spec | P0 | — |
| MVP_SCOPE.md | Escopo/entregas | ✅ | Atualizado | spec | P0 | — |
| ACCESS_CONTROL_POLICY.md | Acesso/permissões | ✅ | Criado (Fase 1) | spec §2/§9 | P0 | — |
| USER_ROLES_AND_PERMISSIONS.md | Papéis detalhados | ❌ | Parcial em ACCESS_CONTROL_POLICY §3 | ACCESS_CONTROL_POLICY | P1 | — |
| DATA_GOVERNANCE.md | Proveniência/validação | ✅ | Criado em docs/governance/ | DOMAIN_MODEL | P0 | — |
| DATA_DICTIONARY.md | Dicionário de dados | ✅ | Criado em docs/data/ | DOMAIN_MODEL | P0 | — |
| DOMAIN_MODEL.md | Modelo de domínio | ✅ | Criado (ADR 0010) | spec §8 | P0 | — |
| GEOGRAPHY_STRATEGY.md | Estratégia territorial | ✅ | Criado em docs/data/ | DOMAIN_MODEL | P0 | — |
| ELECTION_HISTORY.md | Cobertura histórica 1992–2022 | ❌ | — | fontes | P1 | — |
| SOURCE_CATALOG.md | Catálogo de fontes | ❌ | — | coleta inicial | P1 | — |
| DASHBOARD_SPECIFICATION.md | Spec de dashboards | ❌ | Parcial em spec §5 | spec | P1 | — |
| RESEARCH_DESK_SPECIFICATION.md | Spec do Research Desk | ❌ | Parcial em spec §3.2 | spec, IA | P1 | — |
| ADMINISTRATION_SPECIFICATION.md | Spec do admin | ❌ | Parcial em spec §3.3/§6 | spec | P1 | — |
| API_CONTRACTS.md | Contratos de API | ✅ | Criado (conceitual) em docs/api/ | DOMAIN_MODEL | P0 | — |
| ARCHITECTURE.md | Arquitetura oficial | ⚠️ | Existe como docs/architecture/* (3 docs) — consolidar referência | ADRs | P0 | — |
| ROADMAP.md | Roadmap | ✅ | Atualizado (7 entregas) | MVP_SCOPE | P0 | — |
| TESTING_STRATEGY.md | Estratégia de testes | ❌ | — | — | P1 | — |
| CHANGELOG.md | Histórico | ✅ | — | — | P0 | — |
| docs/adr/* | Decisões | ✅ | 10 ADRs; 0001/0003/0005/0009 precisam revisão de foco | — | P0 | — |
| docs/auditoria/* | Auditorias | ✅ | AEI_PROJECT_AUDIT.md | — | — | — |

## Legenda

- ✅ existe e alinhado · ⚠️ existe mas precisa consolidação · ❌ em falta

## Prioridade para a próxima fase

**P0 (antes de codar):** revisar ADRs 0001/0003/0005/0009; consolidar referência ARCHITECTURE; ELECTION_HISTORY.md (definir cobertura 1992–2022); SOURCE_CATALOG.md inicial.

**P1 (durante MVP):** USER_ROLES_AND_PERMISSIONS, DASHBOARD_SPECIFICATION, RESEARCH_DESK_SPECIFICATION, ADMINISTRATION_SPECIFICATION, TESTING_STRATEGY.
