# AEI — Matriz de Documentos Oficiais

> Exigidos pela `FUNCTIONAL_SPECIFICATION.md` v1.2 §12. Estado em **2026-12-19 (pós-Fase 2)**.

| Documento | Finalidade | Localização | Estado | Prioridade |
|---|---|---|---|---|
| README.md | Identidade e entrada | `README.md` | ✅ | P0 |
| PROJECT_STATUS.md | Estado real | `PROJECT_STATUS.md` | ✅ | P0 |
| PRODUCT_VISION.md | Visão | `docs/product/` | ✅ | P0 |
| PRODUCT_GUIDE.md | Guia do produto para todos (problema, solução, IA, objetivos, metodologias) | `docs/product/` | ✅ criado | P0 |
| PRODUCT_MASTER.md | Documento central | `docs/product/` | ✅ | P0 |
| FUNCTIONAL_SPECIFICATION.md | Spec funcional v1.2 | `docs/product/` | ✅ | P0 |
| ELECTION_2027_SPEC.md | Módulo 2027 | `docs/product/` | ✅ | P0 |
| MVP_SCOPE.md | Escopo/entregas | `docs/product/` | ✅ | P0 |
| ACCESS_CONTROL_POLICY.md | Acesso/permissões | `docs/product/` | ✅ | P0 |
| USER_ROLES_AND_PERMISSIONS.md | Papéis/RBAC | `docs/product/` | ✅ criado Fase 2 | P0 |
| DATA_GOVERNANCE.md | Proveniência/validação | `docs/governance/` | ✅ | P0 |
| TRANSPARENCY.md | Transparência e responsabilidade pública | `docs/governance/` | ✅ criado | P0 |
| DATA_DICTIONARY.md | Dicionário de dados | `docs/data/` | ✅ | P0 |
| DOMAIN_MODEL.md | Modelo de domínio (ADR 0010) | `docs/data/` | ✅ | P0 |
| GEOGRAPHY_STRATEGY.md | Estratégia territorial | `docs/data/` | ✅ | P0 |
| ELECTORAL_DATA_INGESTION.md | Ingestão de dados eleitorais (Entrega 2) | `docs/data/` | ✅ criado | P0 |
| TABLE_INVENTORY.md | Inventário completo de tabelas + relacionamentos | `docs/data/` | ✅ criado | P0 |
| ELECTION_HISTORY.md | Cobertura histórica | `docs/product/` | ✅ estrutura criada; dados pendentes de fonte | P1 |
| SOURCE_CATALOG.md | Catálogo de fontes | `docs/product/` | ✅ estrutura criada; validação de acessos pendente | P1 |
| DASHBOARD_SPEC.md | Spec de dashboards | `docs/product/` | ✅ criado Fase 2 | P1 |
| VISUAL_DIRECTION.md | Direção visual e funcional do portal público (identidade, blocos da home, mapa de páginas, estados de UI, regras) | `docs/product/` | 🟡 v0.1 proposta — paleta/tipografia pendentes de aprovação (§9) | P0 |
| RESEARCH_DESK_SPEC.md | Spec do Research Desk | `docs/product/` | ✅ criado Fase 2 | P1 |
| ADMIN_PANEL_SPEC.md | Spec do admin | `docs/product/` | ✅ criado Fase 2 | P1 |
| SOCIAL_COLLECTION_SPEC.md | Spec de coleta e sinais (Ent. 7) | `docs/product/` | ✅ criado | P0 |
| PREDICTION_SPEC.md | Spec de previsões (Ent. 8) | `docs/product/` | ✅ criado | P0 |
| API_CONTRACTS.md | Contratos de API | `docs/api/` | ✅ conceitual | P0 |
| ARCHITECTURE | Arquitetura oficial | `docs/architecture/PLATFORM_ARCHITECTURE.md` (consolidada) + `DDD_CQRS_CLEAN.md` + `USE_CASES.md` + `ERD.md` | ✅ consolidada em PLATFORM_ARCHITECTURE.md; OVERVIEW/DISTRIBUTED detalham | P1 |
| ROADMAP.md | Roadmap | `docs/roadmap/` | ✅ | P0 |
| TESTING_STRATEGY.md | Estratégia de testes | `docs/product/` | ✅ criado Fase 2 | P1 |
| RUNBOOK.md | Operação, backup/restauro, incidentes, homologação | `docs/operations/` | ✅ criado | P0 |
| CHANGELOG.md | Histórico | `CHANGELOG.md` | ✅ | P0 |
| docs/adr/* | Decisões | `docs/adr/` | ✅ 10 ADRs reconciliados | P0 |
| docs/auditoria/* | Auditorias | `docs/auditoria/` | ✅ | — |

## Notas de consolidação (Fase 2)

- **Sem duplicações graves:** ACCESS_CONTROL_POLICY (política) + USER_ROLES_AND_PERMISSIONS (RBAC) complementam-se; ADMIN_PANEL_SPEC (UI/fluxos) vs. FUNCTIONAL_SPEC §6 (requisitos) — sem conflito.
- **Contradições pendentes de decisão humana:**
  1. Versão exata do .NET (spec diz "validar no ambiente").
  2. Fonte oficial de fronteiras históricas de Angola (GEOGRAPHY_STRATEGY §7).
  3. Disponibilidade real dos resultados municipais históricos na CNE.
  4. Modelo de IA do RAG (Ollama local vs. provedor) — golden dataset decide.
- **Documentos "criados" ≠ "concluídos" no sentido de conteúdo:** ELECTION_HISTORY e SOURCE_CATALOG têm estrutura mas dependem de pesquisa/fontes reais — marcado como tal.

## Legenda

✅ existe e alinhado · ⚠️ precisa consolidação · ❌ em falta · 🟡 estrutura sim, conteúdo pendente
