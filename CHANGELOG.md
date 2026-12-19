# Changelog

Todas as alterações notáveis do projeto AEI são documentadas aqui.
Formato baseado em [Keep a Changelog](https://keepachangelog.com/).

## [Unreleased]

### Added
- `docs/architecture/DISTRIBUTED_ARCHITECTURE.md` — documento mestre: 8 domínios (ingestão, mensageria, paralelismo, dados, IA, resiliência, infra, segurança), visão distribuído+paralelo+resilente e roadmap de ADRs.
- `docs/adr/0002-arquitetura-distribuida.md` — ADR aceite: arquitetura distribuída/paralela/resilente em 8 domínios, com princípio "cada componente distribuído justifica-se por problema real".
- `docs/adr/0003` a `0009` — ADRs propostos/adiados: fontes de dados, modelo de dados (PostgreSQL+PostGIS+pgvector), IA distribuída, resiliência/degradação, privacidade/editorial, Kubernetes (adiado), modelo preditivo.
- `docs/architecture/DOMAIN_AND_DATA.md` — conceitos de domínio, rascunho do modelo PostgreSQL, contratos de eventos Kafka e abordagem do modelo preditivo.
- `docs/product/PRODUCT_MASTER.md` — documento mestre do produto (Fase 1): visão, 9 módulos, páginas, fluxos, modelo conceitual, regras de neutralidade, roadmap de 8 fases e ciclo de trabalho.
- `docs/product/PRODUCT_VISION.md` — visão do produto: plataforma pública de inteligência eleitoral, dois ambientes de acesso (público sem login + admin), política de acesso.
- `docs/product/FUNCTIONAL_SPECIFICATION.md` — especificação funcional **v1.2**: enciclopédia histórica/política/de Angola com inteligência territorial; seções 5A–5D (território, rankings votado/mencionado, perfis de pessoas/partidos, conectividade, Memória Política); entidades Person/HistoricalEvent/PublicMention.
- `docs/product/ELECTION_2027_SPEC.md` — especificação do módulo Eleições 2027: 4 etapas do ciclo, entidades de dados, páginas, estados de candidatura, regras editoriais, prioridades P0/P1/P2.
- `docs/product/MVP_SCOPE.md` — plano de 7 entregas do MVP, prioridades do ciclo 2027 e decisão de adiar infraestrutura distribuída.
- `README.md` — identidade do projeto, problema, arquitetura proposta, stack, módulos, casos de uso, diagramas de fluxo (Mermaid), roadmap.
- `PROJECT_STATUS.md` — registo do estado real por área, com regra de "só conta o que foi testado".
- `docs/architecture/OVERVIEW.md` — visão de arquitetura (proposta).
- `docs/adr/` — estrutura de decisões de arquitetura.
- `docs/roadmap/ROADMAP.md` — roadmap por fases.
- `docs/project-progress/` — registos datados de progresso.
- `AEI.md` — secção "Objetivo do projeto" e "Rumo do projeto" clarificando que o AEI prevê eleições em Angola via IA sobre redes sociais.

### Notes
- Nenhuma funcionalidade implementada. Fase de conceção/documentação.
