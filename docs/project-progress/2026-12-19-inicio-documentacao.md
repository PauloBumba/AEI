# Progresso — 2026-12-19

## Feito

- Criado `README.md` com identidade do projeto (previsão eleitoral em Angola via IA sobre redes sociais), problema, arquitetura proposta, stack, módulos, roadmap e regras de ética/fontes.
- Criado `PROJECT_STATUS.md` com estado real por área — tudo marcado como "não iniciado" exceto documentação.
- Criado `CHANGELOG.md`.
- Criada estrutura `docs/` com `architecture/OVERVIEW.md`, `adr/` (índice + ADR 0001 proposto), `roadmap/ROADMAP.md` e `project-progress/`.
- Atualizado `AEI.md` com secção "Objetivo do projeto" e "Rumo do projeto", e aviso de que parte do pacote original não está neste clone.
- Criado `docs/architecture/DOMAIN_AND_DATA.md` — conceitos de domínio, modelo PostgreSQL, contratos de eventos Kafka, abordagem do modelo preditivo.
- Criado `docs/architecture/DISTRIBUTED_ARCHITECTURE.md` — documento mestre dos 8 domínios (ingestão, mensageria/orquestração, processamento paralelo, dados distribuídos, IA distribuída, resiliência, infra/escala, segurança/governança). Três objetivos: distribuído, paralelo, resiliente. Inclui tabela de falhas→comportamento e roadmap de ADRs.

## Decisões tomadas

- O objetivo do AEI foi clarificado: **sistema de IA para prever resultados eleitorais em Angola com base em informação de redes sociais**.
- A sequência antiga (copiar BuildingBlocks do InfraControl) foi marcada como histórica — a reutilização de código passa a ser decisão de implementação, não próximo passo.
- Regra adotada: nada é marcado como concluído sem evidência de execução/teste.

## Decisões de produto tomadas (2026-12-19, com Paulo)

- **Output principal:** previsão de resultados eleitorais (% de voto por partido/província, com intervalo de confiança).
- **Audiência:** jornalistas e cidadãos — clareza e explicabilidade acima de APIs complexas.
- **Fontes:** multi-fonte desde o início (Facebook, X, TikTok atrás de interface comum).
- **IA:** abordagem híbrida — Ollama local + APIs externas pontuais conforme custo/privacidade.
- **Princípio editorial:** previsões são estimativas com incerteza declarada, nunca apresentadas como facto.
- Direção acordada: **arquitetura primeiro, código depois** — evitar "vibe coding"; cada decisão relevante terá ADR.
- **ADR 0002 aceite:** arquitetura distribuída, paralela e resiliente organizada em 8 domínios, com o princípio de que cada componente distribuído precisa de justificativa por problema real (sem Kafka/K8s "por moda"). Detalhes em `docs/adr/0002-arquitetura-distribuida.md`.

- **ADRs 0003–0009 criados (todos "Proposto", exceto 0008 "Adiado"):** fontes de dados por rede, modelo de dados PostgreSQL+PostGIS+pgvector, IA distribuída, resiliência/degradação, privacidade/política editorial, Kubernetes (adiado com gatilhos objetivos) e modelo preditivo (camadas: sinais → índice v1 → estatístico v2 → publicação com histórico de acertos).

## Em aberto / próximos passos

- Rever e aceitar/ajustar ADRs 0001 e 0003–0009 — cada um tem "Pendências" concretas.
- Ações externas do Paulo: aprovação Meta (B6), fonte oficial de resultados (B5), acesso NuGet (B3), envio do pacote completo (B1).
- Primeira tarefa prática futura: golden dataset para avaliação dos modelos de IA.
