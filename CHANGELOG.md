# Changelog

Todas as alterações notáveis do projeto AEI são documentadas aqui.
Formato baseado em [Keep a Changelog](https://keepachangelog.com/).

## [Unreleased]

### Added
- `docs/architecture/DISTRIBUTED_ARCHITECTURE.md` — documento mestre: 8 domínios (ingestão, mensageria, paralelismo, dados, IA, resiliência, infra, segurança), visão distribuído+paralelo+resilente e roadmap de ADRs.
- `docs/adr/0002-arquitetura-distribuida.md` — ADR aceite: arquitetura distribuída/paralela/resilente em 8 domínios, com princípio "cada componente distribuído justifica-se por problema real".
- `docs/adr/0003` a `0009` — ADRs propostos/adiados: fontes de dados, modelo de dados (PostgreSQL+PostGIS+pgvector), IA distribuída, resiliência/degradação, privacidade/editorial, Kubernetes (adiado), modelo preditivo.
- `docs/architecture/DOMAIN_AND_DATA.md` — conceitos de domínio, rascunho do modelo PostgreSQL, contratos de eventos Kafka e abordagem do modelo preditivo.
- `README.md` — identidade do projeto, problema, arquitetura proposta, stack, módulos, casos de uso, diagramas de fluxo (Mermaid), roadmap.
- `PROJECT_STATUS.md` — registo do estado real por área, com regra de "só conta o que foi testado".
- `docs/architecture/OVERVIEW.md` — visão de arquitetura (proposta).
- `docs/adr/` — estrutura de decisões de arquitetura.
- `docs/roadmap/ROADMAP.md` — roadmap por fases.
- `docs/project-progress/` — registos datados de progresso.
- `AEI.md` — secção "Objetivo do projeto" e "Rumo do projeto" clarificando que o AEI prevê eleições em Angola via IA sobre redes sociais.

### Notes
- Nenhuma funcionalidade implementada. Fase de conceção/documentação.
