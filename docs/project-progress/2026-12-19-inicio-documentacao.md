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

- **Fase 2 — Documentos oficiais concluída (2026-12-19):** criados USER_ROLES_AND_PERMISSIONS (RBAC admin + convites + auditoria), ELECTION_HISTORY (estrutura 1992–2027 com estados de cobertura, sem dados inventados), SOURCE_CATALOG (fontes com método/limitações, CNE prioritária), DASHBOARD_SPEC (tipos de indicador separados, regras anti-enviesamento), RESEARCH_DESK_SPEC (RAG, citações obrigatórias, limites, privacidade, golden dataset), ADMIN_PANEL_SPEC (módulos, state machines draft→review→published, versionamento de resultados) e TESTING_STRATEGY (pirâmide, invariantes de dados, critérios por entrega). DOCUMENTS_MATRIX atualizada — todos os documentos exigidos existem; conteúdo factual de ELECTION_HISTORY/SOURCE_CATALOG depende de pesquisa real.
- **Fase 1 — Consolidação documental concluída (2026-12-19):** auditoria completa (`docs/auditoria/AEI_PROJECT_AUDIT.md`) identificou 3 modelos de dados divergentes e contradições com a visão antiga (previsão via redes). Correções: `AEI.md` e `OVERVIEW.md` reescritos; `DOMAIN_AND_DATA.md` marcado obsoleto; ADRs 0001/0003/0004/0005 revistos, 0009 suspenso. Criados: modelo de domínio oficial (`docs/data/DOMAIN_MODEL.md`, ADR 0010 aceite), dicionário de dados, estratégia geográfica, governança/proveniência, política de acesso, contratos de API, matriz de documentos e plano de coleta inicial.
- **Foco estratégico no ciclo 2027:** o primeiro produto do AEI é a **Central de Acompanhamento do Ciclo Eleitoral 2027** (`docs/product/ELECTION_2027_SPEC.md`) — 4 etapas (pré-eleitoral, período eleitoral, dia da votação, pós-eleitoral), 13 entidades de dados, catálogo de páginas `/2027/*`, estados de candidatura explícitos (anunciado→pré-candidato→apresentada→admitida→eleito), regras editoriais (mesmos critérios para todos, sem previsões próprias, fonte obrigatória via SourceClaim, resultados versionados provisório/definitivo) e prioridades P0/P1/P2. A plataforma deve estar operacional **antes da campanha**.
- **Especificação funcional v1.2 aprovada** (`docs/product/`): o AEI é uma **enciclopédia histórica, política e eleitoral de Angola** com inteligência territorial e memória pública — três dimensões: Conhecer, Investigar, Compreender. Novidades v1.2: navegação territorial (Angola→província→município→localidade), **dois rankings independentes** (mais votado oficial vs. mais mencionado/atenção pública, nunca combinados), localização só com evidência, painéis territoriais, perfis biográficos de candidatos e partidos com fontes obrigatórias, linha do tempo da história política, conectividade entre entidades e camada "Memória Política e Institucional". Entidades novas: Person, Mandate, HistoricalEvent, BiographySection, PublicMention, MentionTerritoryLink.
- **Especificação funcional v1.1 aprovada** (`docs/product/`): AEI é plataforma pública de inteligência eleitoral — história, resultados, partidos, candidatos, documentos, indicadores, Research Desk com IA. **Dois ambientes:** público sem login (portal + Research Desk com limites) e administração com login por convite. Área pessoal/cadastro público removidos do MVP. Monitoramento de redes, IA sobre redes e modelo preditivo ficam **pós-MVP**.
- MVP organizado em **7 entregas verificáveis** (fundação → dados eleitorais → portal → dashboards → Research Desk → admin → homologação). Kafka e cluster distribuído adiados até necessidade comprovada.
- README, ROADMAP e PROJECT_STATUS atualizados para a nova definição do produto.

## Em aberto / próximos passos

- Rever e aceitar/ajustar ADRs 0001 e 0003–0009 — cada um tem "Pendências" concretas.
- **Entrega 1 — Fundação**: inspeção do repositório e scaffolding do monorepo (quando autorizado a programar).
- Ações externas do Paulo: fonte oficial de resultados (B5), pacotes NuGet (B3), envio do pacote completo (B1); aprovação Meta (B6) é pós-MVP.
- Primeira tarefa prática futura: golden dataset para avaliação dos modelos de IA.
