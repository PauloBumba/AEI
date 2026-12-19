# AEI — Escopo do MVP e Plano de Entregas

> Complemento de `FUNCTIONAL_SPECIFICATION.md` (v1.2) e `ELECTION_2027_SPEC.md`.
> **Foco estratégico:** o primeiro produto é a **Central de Acompanhamento do Ciclo Eleitoral 2027** — a plataforma deve estar operacional antes da campanha. História eleitoral é a base; o ciclo 2027 é o objetivo.

## 1. Objetivo do MVP

Entregar uma primeira versão pública **confiável**: plataforma de acompanhamento do ciclo eleitoral 2027 + base de história eleitoral, com dados estruturados, documentos e dashboards — Research Desk aberto (sem cadastro) e administração funcional.

> **v1.2:** a especificação foi expandida para uma enciclopédia histórica com inteligência territorial (biografias, história política, painéis por território, dois rankings: mais votado vs. mais mencionado). O MVP mantém o núcleo confiável; a profundidade enciclopédica entra por fases — o modelo de dados já prevê `Person`, `HistoricalEvent`, `Mandate`, `PublicMention`, `TerritoryVersion` para não bloquear evolução.

## 2. Plano de entregas (7 entregas verificáveis)

| # | Entrega | Conteúdo | Natureza |
|---|---|---|---|
| 1 | **Fundação e inventário** | Estrutura do projeto, ambientes, arquitetura, autenticação (admin), banco de dados, documentação | Base técnica |
| 2 | **Dados eleitorais** | Eleições, resultados, partidos, candidatos, geografia, proveniência | Base de informação |
| 3 | **Portal público** | Layouts, navegação, páginas, busca, experiência responsiva | Produto público |
| 4 | **Dashboards** | Indicadores, tabelas, gráficos, mapas, comparações históricas | Visualização |
| 5 | **Research Desk** | RAG, consultas estruturadas, fontes, citações, limites de uso | IA |
| 6 | **Administração** | Gestão de dados, revisão, publicação, usuários, auditoria | Governança |
| 7 | **Homologação** | Testes, segurança, desempenho, backup, restauro, publicação | MVP aprovado |

## 3. Estado das entregas

| Entrega | Estado |
|---|---|
| 1 — Fundação | Não iniciado (documentação em curso) |
| 2 — Dados eleitorais | Não iniciado |
| 3 — Portal público | Não iniciado |
| 4 — Dashboards | Não iniciado |
| 5 — Research Desk | Não iniciado |
| 6 — Administração | Não iniciado |
| 7 — Homologação | Não iniciado |

## 4. Prioridades do ciclo 2027 (ELECTION_2027_SPEC §7)

| Prioridade | Entrega |
|---|---|
| P0 | Estrutura do ciclo eleitoral 2027 e fontes |
| P0 | Cadastro de partidos e candidatos |
| P0 | Biografias e histórico político |
| P0 | Geografia eleitoral e painéis |
| P1 | Notícias, acontecimentos e declarações |
| P1 | Programas e comparação documental |
| P1 | Research Desk com IA |
| P2 | Resultados em tempo real (se fontes oficiais) |
| P2 | Relatório histórico pós-eleitoral |

## 5. Decisão arquitetural do MVP

O AEI nasce com **limites claros entre módulos, contratos de integração e processamento assíncrono**. Porém:

- **Kafka** → adiado até os conectores distribuídos entrarem (pós-MVP).
- **Múltiplos workers de IA / cluster** → adiado.
- **Kubernetes** → adiado (ADR 0008).
- **RabbitMQ + MassTransit** → candidato para filas de tarefas desde a Entrega 1, se justificável; caso contrário, processamento direto.
- **PostgreSQL + PostGIS + pgvector + MinIO + Redis** → base desde o início (pgvector prepara o RAG).

Isto não diminui o objetivo distribuído/paralelo/resiliente (ADR 0002): implementa-se e mede-se cada mecanismo quando necessário, em vez de adicionar complexidade sem benefício demonstrado.

## 6. Próximo passo

**Entrega 1 — Fundação e inventário**: inspeção completa do repositório (o que já existe do InfraControl é matéria-prima, não produto), depois scaffolding do monorepo conforme a especificação.
