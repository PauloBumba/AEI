# Changelog

Todas as alterações notáveis do projeto AEI são documentadas aqui.
Formato baseado em [Keep a Changelog](https://keepachangelog.com/).

### Added (Frontend — direção visual aplicada: tema híbrido + Layout + Homepage, 2026-12-20)
- `apps/frontend/aei-web/src/theme.ts` — sistema de design híbrido aprovado (P1/P2): camada analítica escura `C` (azul profundo `#0B2545`, dourado `#C9A227`, verde de dados `#1B998B`) + camada institucional clara `L` (cinza `#F4F6F8`, branco, azul institucional `#1D4E89`), estilos `cardL`/`microL`/`pageLight`, `LoadState` e `today()` para `SourceChip`.
- `src/components/Layout.tsx` — cabeçalho e rodapé institucionais claros; navegação principal conforme `VISUAL_DIRECTION.md` §2.0 (Início, Eleições, Províncias, Redes sociais → `/2027/sinais`, Análises, Metodologia) + links secundários no rodapé, aviso "atenção ≠ intenção de voto" e data de atualização.
- `src/pages/Home.tsx` — homepage com os 6 blocos da direção: hero, indicadores nacionais (painel escuro, 4 StatCards com estado honesto "Sem dados carregados"), histórico eleitoral (anos vindos de `/api/elections` → `/resultados` com ano via `location.state`), inteligência territorial (estado "em preparação" por P5 + chips das 21 províncias), monitoramento digital (`/api/social-platforms` com estado por plataforma: ativa/sem credenciais/acesso restrito), análises (gráfico SVG de linha com `DemoBanner` "Dados fictícios") e pesquisa/relatórios.
- `src/index.css`, `index.html` — fundo claro base, `lang="pt"`, título e meta description do AEI.
- `src/pages/Resultados.tsx` + `Historia.tsx` — seleção de ano via estado de navegação; dourado hardcoded substituído por `C.accentDim`.
- `docs/product/VISUAL_DIRECTION.md` §9 — P1/P2/P6 aprovados e aplicados; P3, P4 e P5 permanecem pendentes.
- Verificação: `npm run build` OK · `oxlint` sem erros novos.

### Added (Direção visual do portal público — 2026-12-20)
- `docs/product/VISUAL_DIRECTION.md` — primeiro documento de direção visual e funcional do portal público: princípio híbrido (institucional claro + painéis analíticos escuros), paleta proposta com tokens (valores pendentes de aprovação §9), estrutura da página inicial em 6 blocos, mapa completo de páginas mapeado às rotas oficiais da `FUNCTIONAL_SPECIFICATION.md` §3.1, comportamento das principais telas, 12 regras obrigatórias, matriz de estados de UI (loading/ok/empty/error/partial), requisitos de responsividade/acessibilidade/resiliência e critérios de aceite. Limites explícitos do agente implementador (§0): não inventar rotas, não alterar arquitetura, não publicar números sem fonte.
- `DOCUMENTS_MATRIX.md` — novo documento indexado (P0).

### Added (Especificação de ingestão eleitoral — Entrega 2, 2026-12-19)
- `docs/data/ELECTORAL_DATA_INGESTION.md` — modos de ingestão (importação estruturada, extração documental, registo manual, eventos Kafka), proveniência obrigatória, chaves de deduplicação, regra de divisão administrativa por data (Lei 14/24), limitações honestas (B5) e critérios de conclusão da Entrega 2.
- `DOCUMENTS_MATRIX.md` — novo documento indexado.

### Added (Entrega 2 — dados eleitorais + ingestão social estruturada, 2026-12-19)
- `apps/backend/AEI.Api/Domain/` — 19 entidades do modelo de dados (eleições, províncias, partidos, candidatos, resultados oficiais, plataformas sociais, publicações, análises, métricas de atenção, previsões, backtests, pesquisas, execuções de coleta) + DbContext + índices de deduplicação.
- `apps/backend/AEI.Api/Domain/SeedData.cs` — seed com 21 províncias (Lei n.º 14/24, vigente 01/01/2025), ciclos eleitorais 1992–2027 e 4 plataformas sociais.
- `apps/backend/AEI.Api/Program.cs` — endpoints públicos de leitura: `/api/provinces`, `/api/elections`, `/api/elections/{year}/results`, `/api/social-platforms`; seed no arranque (dev).
- `apps/ai/aei_collectors/` — módulo de ingestão social: `SocialContent` normalizado, 4 coletores (Facebook/YouTube/X/TikTok) com credenciais, rate-limit, retry, paginação e dedup; catálogo administrável de alvos; eventos Kafka `aei.social.{raw,validated,rejected,metrics.updated,collection.failed}.v1`; scheduler fora da API HTTP. **Nenhuma plataforma integrada — depende de credenciais (B6).**
- `apps/ai/tests_collectors/` — 8 testes: normalização das 4 plataformas, exigência de credenciais, dedup, eventos Kafka, catálogo.
- `PROJECT_STATUS.md` e `docs/product/MVP_SCOPE.md` — estado real sincronizado com o roadmap de 9 entregas.
- Bloqueios B8 (runtime Docker) e B9 (sede de Cubango) abertos.

### Added (Arquitetura pré-código — casos de uso + DER + DDD/CQRS, 2026-12-19)
- `docs/architecture/USE_CASES.md` — diagrama de casos de uso, fluxos detalhados e sequências críticas.
- `docs/architecture/ERD.md` — diagrama entidade-relacionamento derivado do DOMAIN_MODEL.
- `docs/architecture/DDD_CQRS_CLEAN.md` — estrutura do monorepo, bounded contexts, aplicação de CQRS e Clean Architecture.
- `docs/architecture/PLATFORM_ARCHITECTURE.md` — arquitetura geral da plataforma consolidada (visão, fluxos, decisões, NFRs).
- `docs/product/DOCUMENTS_MATRIX.md` — linha ARCHITECTURE atualizada: consolidada em PLATFORM_ARCHITECTURE.md.

### Added (Fase 2 — documentos oficiais, 2026-12-19)
- `docs/product/USER_ROLES_AND_PERMISSIONS.md` — RBAC admin, convites, permissões, auditoria.
- `docs/product/ELECTION_HISTORY.md` — estrutura histórica 1992–2027 com estados de cobertura (sem dados inventados).
- `docs/product/SOURCE_CATALOG.md` — catálogo de fontes com método de coleta e limitações.
- `docs/product/DASHBOARD_SPEC.md` — spec de dashboards públicos e separação de tipos de indicador.
- `docs/product/RESEARCH_DESK_SPEC.md` — spec do Research Desk (RAG, citações, limites, privacidade, avaliação).
- `docs/product/ADMIN_PANEL_SPEC.md` — spec do painel admin (módulos, state machines, fluxos de aprovação).
- `docs/product/TESTING_STRATEGY.md` — pirâmide de testes, critérios por entrega, invariantes de dados.
- `docs/auditoria/AEI_PROJECT_AUDIT.md` — auditoria completa do projeto.
- `docs/data/DOMAIN_MODEL.md` — modelo de domínio oficial (ADR 0010).
- `docs/data/DATA_DICTIONARY.md` — dicionário de dados conceitual.
- `docs/data/GEOGRAPHY_STRATEGY.md` — estratégia geográfica/histórica.
- `docs/governance/DATA_GOVERNANCE.md` — política de proveniência e validação.
- `docs/product/ACCESS_CONTROL_POLICY.md` — política de acesso.
- `docs/product/DOCUMENTS_MATRIX.md` — matriz dos 18+ documentos oficiais.
- `docs/product/CONTENT_COLLECTION_PLAN.md` — plano de coleta inicial.
- `docs/api/API_CONTRACTS.md` — contratos conceituais de API.
- `docs/adr/0010-modelo-de-dominio.md` — ADR aceite do modelo de domínio.

### Changed (Fase 1)
- `AEI.md` — reescrito: objetivo = enciclopédia + ciclo 2027; remove contradições e links partidos.
- `docs/architecture/OVERVIEW.md` — reescrito alinhado com spec v1.2 (MVP simples; Kafka/K8s pós-MVP).
- `docs/architecture/DOMAIN_AND_DATA.md` — marcado como parcialmente obsoleto (substituído por DOMAIN_MODEL).
- ADRs 0001, 0003, 0004, 0005 revistos; 0009 suspenso (sem previsões próprias).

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

### Changed (README atualizado, 2026-12-19)
- `README.md` — reescrito: foco no ciclo 2027, nova arquitetura MVP (sem ingestão de redes sociais), stack alinhada, estrutura do repo atual+alvo, documentos-chave, casos de uso, roadmap de entregas e links para toda a documentação nova.

### Changed (v1.3 — direção preditiva, 2026-12-19)
- **Nova visão:** AEI = plataforma de inteligência eleitoral preditiva para Angola 2027 (coleta de sinais públicos + IA + estimativas com incerteza), preservando enciclopédia e resultados oficiais.
- `docs/product/PRODUCT_VISION.md` — reescrito (v1.4).
- `docs/product/FUNCTIONAL_SPECIFICATION.md` — v1.3: §5E Análise preditiva, novas rotas `/previsoes`, `/2027/sinais`, `/2027/previsoes`, admin `/admin/coleta|previsoes|modelos`, entidades de sinais/predição, critérios de aceitação 18–20.
- `docs/product/PRODUCT_MASTER.md` — visão, módulo Sinais e Previsões, regras, ADRs.
- `docs/product/MVP_SCOPE.md` — 9 entregas (novas: Coleta e sinais; Previsões), prioridades P0/P1.
- `docs/product/ELECTION_2027_SPEC.md` — módulo preditivo, páginas e entidades v1.3.
- `docs/product/DASHBOARD_SPEC.md` — tipo "Estimativa preditiva" + dashboards de atenção/previsões.
- `docs/adr/0009-modelo-preditivo.md` — **reativado/aceite** (camadas, calibração, incerteza, backtesting).
- `docs/adr/0003` e `0005` — revistos: redes sociais = fonte primária; IA = RAG + análise de sinais.
- `docs/data/DOMAIN_MODEL.md` + `docs/architecture/ERD.md` — entidades SocialPlatform…PredictionEstimate, BacktestResult, PollingSurvey.
- `docs/architecture/PLATFORM_ARCHITECTURE.md` §6 — decisões técnicas resolvidas (.NET 10 LTS, EF Core, Identity, RabbitMQ sim, Redis cache-aside).
- `README.md` — visão preditiva, pipeline, roadmap de 9 entregas.

### Changed (fluxo canónico do pipeline, 2026-12-19)
- `docs/architecture/PLATFORM_ARCHITECTURE.md` — nova secção "Fluxo canónico do pipeline": Fontes → Conectores → Kafka dados_brutos → Ingestor → domínio AnaliseRedeSocial → PostgreSQL+Outbox → RabbitMQ pipeline_llm_queue → executores IA (vLLM/Ollama/APIs) → PostgreSQL inteligência eleitoral. Estado honesto: desenho alvo, componentes entram só quando implementados.
- `docs/adr/0001-stack-e-broker.md` — Kafka reaberto para avaliação na Entrega 1 (coleta = núcleo do produto v1.3); RabbitMQ mantém-se para pipeline_llm_queue.

### Changed (arquitetura distribuída oficial, 2026-12-19)
- `docs/architecture/PLATFORM_ARCHITECTURE.md` — nova secção "Arquitetura oficial — Distributed Intelligence Architecture": 8 camadas, responsabilidade por tecnologia (Kafka=stream, RabbitMQ=tasks, MassTransit=abstração, Redis=não-persistência), 7 tipos de workers, confiabilidade (Outbox/Inbox/idempotência/DLQ), distribuição em 5 clusters, roadmap de 7 fases.
- `docs/product/MVP_SCOPE.md` — Kafka faz parte da arquitetura oficial; RabbitMQ+MassTransit+Outbox desde Entrega 1.
- Decisões resolvidas: .NET 10 LTS, EF Core, Identity, Kafka+RabbitMQ híbrido, Redis cache-aside, scikit-learn/XGBoost/PyTorch para analytics.

### Added (especificação de arquitetura distribuída, 2026-12-19)
- `docs/architecture/EVENT_DRIVEN_ARCHITECTURE.md` — tópicos Kafka, filas RabbitMQ, contrato de evento versionado, correlação, reprocessamento, garantias.
- `docs/architecture/MESSAGING_AND_RESILIENCE.md` — responsabilidades Kafka/RabbitMQ/MassTransit/Redis, Outbox/Inbox, idempotência, retry, circuit breaker, DLQ, concorrência por tarefa.
- `docs/architecture/DISTRIBUTED_PROCESSING.md` — 9 tipos de workers, escalonamento horizontal, backpressure, limites GPU/CPU, autoscaling por métricas, testes de carga.
- `docs/architecture/AI_PIPELINE.md` — 3 áreas de IA (NLP/LLM/ML), 10 passos por publicação, seleção de modelos, distinções metodológicas, calibração.
- `docs/architecture/DATA_ARCHITECTURE.md` — papéis PostgreSQL/PostGIS/pgvector/MinIO/Redis/Kafka, não-duplicação.
- `docs/architecture/DEPLOYMENT_ARCHITECTURE.md` — Docker Compose → 5 clusters → K8s quando justificado.
- `docs/architecture/OBSERVABILITY.md` — OTel/Prometheus/Grafana/Loki, instrumentação, dashboards, correlação.
- `docs/architecture/SECURITY_ARCHITECTURE.md` — acesso, Identity, privacidade, proteção, conformidade.
- `docs/product/TESTING_STRATEGY.md` — +secção 11: testes de arquitetura distribuída.

### Added (Entrega 1 — Fundação, 2026-12-19)
- Monorepo: `apps/backend` (.NET 10 API), `apps/frontend` (React+TS), `apps/ai` (FastAPI), `building-blocks/contracts`, `infrastructure`, `scripts`, `docs/development`.
- `docker-compose.yml` — postgres+postgis+pgvector, kafka, rabbitmq, redis, minio, ollama; volumes, health checks, rede interna.
- Backend: health checks, EF Core/Postgres, MassTransit+RabbitMQ (demo pub/sub), Swagger, logs estruturados.
- Frontend: página de status que consulta `/api/status` da API e `/health` da IA.
- AI service: FastAPI modular, health, config por ambiente, endpoint demonstrativo, 3 testes pytest (passaram).
- Contratos: envelope JSON Schema + exemplos SocialContent.Collected/AnalysisRequested.
- `docs/development/SETUP.md` — instruções completas.
- Verificado: `dotnet build` OK, `npm run build` OK, `pytest` 3 passed, `docker compose config` válido.
- **Pendente:** testes de runtime com infra (pull de imagens falhou neste ambiente — minio/postgis); Kafka pub/sub e fluxo demo a verificar quando Docker disponível.

### Changed (MassTransit como abstração única, 2026-12-19)
- Decisão registada: todo o código de mensageria usa MassTransit para Kafka (`MassTransit.Kafka`, rider/topic endpoint) e RabbitMQ (`MassTransit.RabbitMQ`, filas de tarefas). Documentado em `MESSAGING_AND_RESILIENCE.md` e ADR 0001.
- Backend: `MassTransit.Kafka` adicionado; `DemoEventMessage`/`DemoEventConsumer` criados; `/api/demo/publish` publica task (RabbitMQ) + event (Kafka) com `CorrelationId` partilhado. `dotnet build` OK.
