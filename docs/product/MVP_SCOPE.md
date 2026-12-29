# AEI — Escopo do MVP e Plano de Entregas

> Complemento de `FUNCTIONAL_SPECIFICATION.md` (v1.3) e `ELECTION_2027_SPEC.md`.
> **Foco estratégico (v1.3):** o AEI é uma **plataforma de inteligência eleitoral preditiva** para Angola 2027 — coleta de sinais públicos (redes sociais, notícias, fontes oficiais), análise por IA e estimativas de cenários com incerteza. A enciclopédia e os resultados oficiais são a base e a âncora de calibração.

## 1. Objetivo do MVP

Entregar uma primeira versão pública **confiável e preditiva**: plataforma de acompanhamento do ciclo eleitoral 2027 + base histórica + **pipeline de coleta de sinais** + **primeiras estimativas com incerteza** — Research Desk aberto (sem cadastro) e administração funcional.

> **v1.3:** a especificação foi atualizada para incluir análise preditiva (ADR 0009 reativado). O MVP passa a incluir: coleta de publicações públicas, classificação por IA (entidade/tema/sentimento), agregação de atenção por plataforma/região e **estimativas v1** (índice de atenção calibrado) — estimativas estatísticas completas (Camada 3) entram quando houver dados suficientes. A enciclopédia histórica e resultados oficiais continuam.

## 2. Plano de entregas (9 entregas verificáveis)

| # | Entrega | Conteúdo | Natureza |
|---|---|---|---|
| 1 | **Fundação e inventário** | Estrutura do projeto, ambientes, arquitetura, autenticação (admin), banco de dados, documentação | Base técnica |
| 2 | **Dados eleitorais** | Eleições, resultados, partidos, candidatos, geografia, proveniência | Base de informação |
| 3 | **Portal público** | Layouts, navegação, páginas, busca, experiência responsiva | Produto público |
| 4 | **Dashboards** | Indicadores, tabelas, gráficos, mapas, comparações históricas | Visualização |
| 5 | **Research Desk** | RAG, consultas estruturadas, fontes, citações, limites de uso | IA |
| 6 | **Administração** | Gestão de dados, revisão, publicação, usuários, auditoria | Governança |
| 7 | **Coleta e sinais** | Conectores de fontes públicas, classificação IA, agregação de atenção | Inteligência |
| 8 | **Previsões** | Índice de atenção v1, estimativas com incerteza, backtesting | Preditivo |
| 9 | **Homologação** | Testes, segurança, desempenho, backup, restauro, publicação | MVP aprovado |

## 3. Estado das entregas

| Entrega | Estado |
|---|---|
| 1 — Fundação | **Concluída** — monorepo + Compose + contratos + MassTransit (RabbitMQ+Kafka); builds e testes passam; **runtime verificado 2026-12-27** (RUNBOOK §3; exceções: MinIO exige `docker login` no Docker Hub, Ollama usa a instância do host) |
| 2 — Dados eleitorais | **Em curso** — modelo de domínio (19 entidades) + seed (21 províncias Lei 14/24, ciclos 1992–2027, plataformas) + endpoints de leitura implementados; infra de ingestão Kafka preparada; falta persistir resultados oficiais com proveniência (B5) |
| 3 — Portal público | **Concluído** — 24 rotas da §3.1, estados honestos §6.1, responsivo, QA Playwright 27/27 |
| 4 — Dashboards | **Parcial** — dashboard administrativo com KPIs reais, sinais e estimativas + gráficos do portal; painéis avançados (mapa P5+) por entregar |
| 5 — Research Desk | **Concluído** — legado `/api/research/{ask,gaps,web}` e backend novo CQRS `/api/v1/research/*` (RAG + web + citações), com avaliação (golden set) |
| 6 — Administração | **Parcial** — app `/admin/*` (21 rotas, QA 41/41) com login HMAC interino (ADR 003) + Governance read (auditoria/publicação/RBAC); gestão de utilizadores e consola RAG sem endpoints — páginas em vazio honesto |
| 7 — Coleta e sinais | **Estrutura adiantada** — módulo `aei_collectors` (Python) com Facebook/YouTube/X/TikTok collectors, normalização, catálogo de monitorização, eventos Kafka `aei.social.*.v1`, scheduler e dedup — testado (11 testes); **nenhuma plataforma declarada integrada**: todas dependem de credenciais/aprovação (B6); ativação prevista nesta entrega |
| 8 — Previsões | **Parcial** — Predictions CQRS read (`/api/v1/{predictions/*,polls}`) com incerteza+disclaimer, sondagens e backtests no legado; calibração contínua pendente |
| 9 — Homologação | **Em curso** — 78/78 testes de integração + QA dos frontends; backup/restauro validados 2026-12-27; segurança, desempenho e publicação pendentes |

## 4. Prioridades do ciclo 2027 (ELECTION_2027_SPEC §7)

| Prioridade | Entrega |
|---|---|
| P0 | Estrutura do ciclo eleitoral 2027 e fontes |
| P0 | Cadastro de partidos e candidatos |
| P0 | Biografias e histórico político |
| P0 | Geografia eleitoral e painéis |
| P0 | **Coleta de sinais públicos** (plataformas com API aprovada) |
| P1 | Notícias, acontecimentos e declarações |
| P1 | Programas e comparação documental |
| P1 | Research Desk com IA |
| P1 | **Estimativas preditivas v1** (atenção calibrada, com incerteza) |
| P2 | Resultados em tempo real (se fontes oficiais) |
| P2 | Relatório histórico e análise pós-eleitoral |
| P2 | Modelo estatístico completo (Camada 3) com dados suficientes |

## 5. Decisão arquitetural do MVP

O AEI nasce com **limites claros entre módulos, contratos de integração e processamento assíncrono**. Porém:

- **Kafka** → faz parte da arquitetura oficial (v1.3); entra na fase de ingestão com contratos de eventos definidos — não como requisito de escala desde o dia 1.
- **Múltiplos workers de IA / cluster** → fases posteriores (escala).
- **Kubernetes** → adiado (ADR 0008) até produção o justificar.
- **RabbitMQ + MassTransit + Outbox** → sim, desde a Entrega 1 — filas de trabalho tipadas para workers.
- **PostgreSQL + PostGIS + pgvector + MinIO + Redis** → base desde o início.

Isto não diminui o objetivo distribuído/paralelo/resiliente (ADR 0002): implementa-se e mede-se cada mecanismo quando necessário.

## 6. Próximo passo

**Entrega 1 — Fundação e inventário**: inspeção completa do repositório (o que já existe do InfraControl é matéria-prima, não produto), depois scaffolding do monorepo conforme a especificação.
