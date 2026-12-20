# AEI — Auditoria Completa do Projeto

> **Data:** 2026-12-19 · **Tipo:** auditoria (sem implementação, sem alterações de código)
> **Método:** inspeção direta do repositório (`git ls-files`, leitura de todos os documentos, verificação de existência de código).

---

## A. Resumo executivo

**O AEI hoje é um projeto exclusivamente documental.** O repositório contém 24 ficheiros, todos Markdown ou configuração — **zero linhas de código**: sem backend, sem frontend, sem testes, sem Docker, sem CI.

A documentação é **extensa e de boa qualidade**: visão do produto, especificação funcional v1.2, especificação do módulo 2027, 9 ADRs, arquitetura distribuída, roadmap e registo de progresso. O projeto tem uma direção clara e bem definida.

**Principais conclusões:**

1. **Conformidade com a visão: PARCIAL** — a visão está documentada e é coerente, mas nada está implementado. O produto não existe ainda.
2. **Risco documental real:** parte da documentação de arquitetura (`DOMAIN_AND_DATA.md`, `OVERVIEW.md`, ADRs 0001/0003/0005/0009) ainda reflete a visão **anterior** (previsão eleitoral via redes sociais). A especificação de produto evoluiu para "enciclopédia + ciclo 2027", mas a arquitetura de dados não acompanhou — existe **contradição entre modelo de dados e entidades funcionais aprovadas**.
3. **Documentação incompleta face à própria especificação:** a spec §12 lista 18 documentos oficiais; só 5 existem em `docs/product/`.
4. **Material de referência ausente:** `codigo-base/` (InfraControl) e `repositorio/` são referenciados mas não existem neste clone (bloqueio B1).
5. **O maior risco não é técnico, é de escopo/prazo:** ~8 meses até à janela provável de votação (agosto/2027) e zero código.

---

## B. Matriz de conformidade

Estados: CONFORME · PARCIALMENTE CONFORME · NÃO CONFORME · NÃO IMPLEMENTADO · NÃO VERIFICADO

| Área auditada | Estado | Evidência |
|---|---|---|
| Visão do produto documentada | CONFORME | `docs/product/PRODUCT_VISION.md`, `PRODUCT_MASTER.md` |
| Especificação funcional | CONFORME | `FUNCTIONAL_SPECIFICATION.md` v1.2 |
| Módulo Eleições 2027 | CONFORME (documental) | `ELECTION_2027_SPEC.md` |
| Modelo de acesso (sem login público) | CONFORME (documental) | spec §2; nada implementado |
| Arquitetura distribuída/paralela/resilente | PARCIALMENTE CONFORME | ADR 0002 aceite; mas ADRs 0001/0003/0005/0009 desatualizados vs. foco 2027 |
| Modelo de dados (entidades 2027) | PARCIALMENTE CONFORME | spec §8 lista entidades; `DOMAIN_AND_DATA.md` usa modelo antigo de previsão |
| Backend .NET | NÃO IMPLEMENTADO | zero ficheiros `.cs`/`.sln` |
| Frontend React | NÃO IMPLEMENTADO | zero `.tsx`/`package.json` |
| Serviço IA (Python/FastAPI) | NÃO IMPLEMENTADO | zero `.py` |
| PostgreSQL/PostGIS/pgvector | NÃO IMPLEMENTADO | sem migrations/DDL |
| RabbitMQ/MassTransit/Kafka/Redis/MinIO/Ollama | NÃO IMPLEMENTADO | apenas referenciados em docs |
| Docker/CI/CD | NÃO IMPLEMENTADO | sem Dockerfile, sem workflows |
| Testes | NÃO IMPLEMENTADO | nenhum |
| Pesquisa/monitoramento de fontes | NÃO IMPLEMENTADO | adiado pós-MVP por decisão |
| Documentação | PARCIALMENTE CONFORME | boa cobertura, mas 13 docs da spec §12 em falta e contradições internas |
| Código do InfraControl (referência) | NÃO VERIFICADO | ausente do clone (B1) |

---

## C. Auditoria por módulo

Para cada módulo: **documentação existe; implementação não existe.**

| # | Módulo | Documentação | Implementação | Evidência |
|---|---|---|---|---|
| 1 | História de Angola | Parcial (spec §4.2, PRODUCT_MASTER) | Nenhuma | sem páginas/rotas |
| 2 | Pessoas/biografias | Parcial (spec §5B.1) | Nenhuma | sem entidades implementadas |
| 3 | Partidos | Parcial (spec §4.5, §5B.3) | Nenhuma | — |
| 4 | Eleições e resultados | Sim (spec §4.3–4.4, 2027_SPEC) | Nenhuma | — |
| 5 | Geografia/inteligência territorial | Sim (spec §5A, §5A.7) | Nenhuma | PostGIS previsto, não usado |
| 6 | Acontecimentos e memória | Parcial (§5D Memória Política) | Nenhuma | — |
| 7 | Documentos e fontes | Sim (§4.8, §4.11) | Nenhuma | — |
| 8 | Indicadores/dashboards | Sim (§4.10, §5) | Nenhuma | — |
| 9 | AI Research Desk | Sim (§3.2) | Nenhuma | RAG previsto, não existe |
| 10 | Administração | Sim (§3.3, §6) | Nenhuma | — |

**Não existem:** páginas frontend, endpoints backend, entidades/tabelas, componentes, validações ou testes de qualquer módulo. Toda a evidência é documental.

---

## D. Problemas encontrados

### Impacto funcional
- **D1 (crítico):** produto 100% por implementar; prazo até ~agosto/2027 apertado.
- **D2:** dados de 2027 (registo eleitoral, CNE, candidatos) não existem no sistema — dependem de coleta manual inicial.

### Impacto arquitetural
- **D3 (alto):** contradição entre especificação v1.2 (enciclopédia + ciclo 2027) e documentos de arquitetura/dados anteriores (previsão via redes sociais):
  - `docs/architecture/DOMAIN_AND_DATA.md` — modelo centrado em `predictions`, `signals`, `aggregates` de menções em redes; **não contém** ElectionCycle, Candidacy, PublicStatement, SourceClaim, TerritoryVersion.
  - `docs/architecture/OVERVIEW.md` — pipeline Kafka/social media como fluxo principal.
  - `docs/adr/0001` — broker Kafka+RabbitMQ proposto; spec diz Kafka adiado.
  - `docs/adr/0003`, `0005`, `0009` — centrados em fontes de redes sociais e modelo preditivo (pós-MVP).
- **D4:** falta ADR do **modelo de dados do ciclo 2027** (entidades da spec §8 do 2027_SPEC nunca viraram ADR nem DDL).
- **D5:** `ELECTION_2027_SPEC.md` lista 13 entidades; `FUNCTIONAL_SPECIFICATION.md` §8 lista outras (~30); `DOMAIN_AND_DATA.md` lista um terceiro conjunto — **três modelos de dados diferentes coexistem**.

### Impacto documental
- **D6:** spec §12 exige 18 documentos oficiais; existem 5 em `docs/product/`. Em falta: `ACCESS_CONTROL_POLICY.md`, `USER_ROLES_AND_PERMISSIONS.md`, `DATA_GOVERNANCE.md`, `DATA_DICTIONARY.md`, `ELECTION_HISTORY.md`, `SOURCE_CATALOG.md`, `GEOGRAPHY_STRATEGY.md`, `DASHBOARD_SPECIFICATION.md`, `RESEARCH_DESK_SPECIFICATION.md`, `ADMINISTRATION_SPECIFICATION.md`, `API_CONTRACTS.md`, `ARCHITECTURE.md` (existe em docs/architecture mas nome diferente), `TESTING_STRATEGY.md`.
- **D7:** `AEI.md` ainda descreve objetivo como "prever eleições via redes sociais" na secção histórica — parcialmente corrigido, mas secções antigas ("Como começar", bloqueios B1–B7 do plano InfraControl) podem confundir novos leitores.
- **D8:** `docs/architecture/OVERVIEW.md` e `DISTRIBUTED_ARCHITECTURE.md` não referenciam a especificação v1.2 nem o módulo 2027.

### Qualidade
- **D9:** `PROJECT_STATUS.md` está correto e honesto — bom.
- **D10:** `documentacao/` contém apenas README + arquivo; os documentos referenciados no README original (AEI_TAREFAS.md, REUSE_LEDGER.md, etc.) **não existem** — links partidos em `AEI.md`.

---

## E. Contradições

| # | Contradição | Documentos envolvidos |
|---|---|---|
| C1 | Produto = "prever eleições via redes sociais" vs. "enciclopédia + ciclo 2027" | AEI.md/OVERVIEW/DOMAIN_AND_DATA/ADR0009 vs. FUNCTIONAL_SPECIFICATION v1.2 + ELECTION_2027_SPEC |
| C2 | Kafka como componente central vs. "Kafka adiado pós-MVP" | OVERVIEW/DISTRIBUTED_ARCH/ADR0001 vs. MVP_SCOPE §5 |
| C3 | Três modelos de dados distintos | DOMAIN_AND_DATA.md vs. FUNCTIONAL_SPEC §8 vs. ELECTION_2027_SPEC §4 |
| C4 | Stack IA "Python+Ollama" vs. "Python+FastAPI" | README/ADR0001 vs. FUNCTIONAL_SPEC §12 (v1.1) |
| C5 | Links para documentos inexistentes | AEI.md → documentacao/*.md (só README e arquivo existem) |

---

## F. Funcionalidades ausentes

**Tudo o que é código:** monorepo, backend .NET, frontend React, serviço IA, PostgreSQL/PostGIS/pgvector, MinIO, Redis, RabbitMQ, Docker Compose, CI, testes, deploy.

**Tudo o que é conteúdo:** dados de 2027 (CNE, registo eleitoral), histórico 1992–2022, partidos, candidatos, biografias, documentos, geografia (limites PostGIS), fontes catalogadas.

**Documentos:** os 13 documentos oficiais em falta (ver D6).

---

## G. Débitos técnicos e decisões pendentes

1. **ADR do modelo de dados 2027** — consolidar as 3 fontes de modelo de dados num só.
2. **Revisar ADRs 0001, 0003, 0005, 0009** — atualizar ou marcar como "pós-MVP/obsoleto face a v1.2".
3. **Atualizar DOMAIN_AND_DATA.md e OVERVIEW.md** — alinhar com especificação v1.2.
4. **Criar os documentos oficiais em falta** (prioridade: DATA_DICTIONARY, GEOGRAPHY_STRATEGY, ACCESS_CONTROL_POLICY, API_CONTRACTS).
5. **Resolver B1** — pacote `codigo-base/`/`repositorio/` ausente; decidir se se traz ou se começa do zero.
6. **Definir stack .NET exata** (a spec diz "validar versão no ambiente" — .NET 8/9/10?).
7. **Estratégia de conteúdo inicial** — quem/como insere os primeiros dados (2027 + histórico)?

---

## H. Roadmap recomendado

| Fase | Conteúdo | Dependências |
|---|---|---|
| **A — Consolidação documental** (agora) | Corrigir contradições C1–C5; criar docs em falta prioritários; ADR modelo de dados 2027 | nenhuma |
| **B — Fundação técnica** | Monorepo, Docker Compose (PG+PostGIS+pgvector+MinIO+Redis), backend .NET esqueleto, frontend React esqueleto, auth admin | A parcial |
| **C — Dados base** | Modelo físico, geografia (províncias/municípios), partidos, ciclo 2027, entidades-base | B |
| **D — Portal MVP** | Home, história, eleições, resultados, partidos, candidatos, documentos, admin básico | C |
| **E — Research Desk** | FastAPI + RAG + pgvector + citações + rate limiting | C |
| **F — Ciclo 2027 ativo** | Candidaturas, declarações, acontecimentos, cronologia — operação contínua até agosto/2027 | D+E |
| **G — Homologação** | Testes, segurança, backup, deploy | F |

---

## I. Conclusão

1. **O projeto corresponde à visão do AEI?** — A *documentação* sim, de forma consistente e detalhada. A *implementação* não existe — nada a que comparar ainda.
2. **O direcionamento para 2027 está representado?** — Sim, em `ELECTION_2027_SPEC.md` e `MVP_SCOPE.md`. Mas a arquitetura/dados ainda refletem a visão antiga — precisa de reconciliação (D3–D5).
3. **A arquitetura suporta a evolução planejada?** — A arquitetura *alvo* (ADR 0002, 8 domínios) é sólida e suporta. A stack do MVP (Compose, sem Kafka/K8s) é adequada. Falta o ADR do modelo de dados.
4. **O modelo de dados é suficiente?** — A spec funcional lista entidades suficientes; **mas há 3 modelos de dados divergentes** que precisam ser consolidados num só antes de codar.
5. **A experiência pública está corretamente definida?** — Sim: sem login, rotas, painéis e regras anti-enviesamento bem especificados.
6. **O Research Desk está alinhado?** — Documentalmente sim (público, com limites, citações); nada implementado.
7. **Cinco próximos passos mais importantes:**
   1. Resolver contradições documentais (alinhar arquitetura/dados com spec v1.2+2027).
   2. Escrever o **ADR do modelo de dados** consolidado (base para todo o código).
   3. Criar documentos oficiais prioritários em falta (DATA_DICTIONARY, GEOGRAPHY_STRATEGY, ACCESS_CONTROL_POLICY).
   4. Resolver B1 e iniciar a **Entrega 1** (monorepo + Docker Compose + esqueleto backend/frontend).
   5. Definir a **estratégia de conteúdo inicial** — quem insere os primeiros dados de 2027 e do histórico.

---

*Auditoria realizada sem alterar código ou documentação existente. O único artefacto criado é este relatório.*
