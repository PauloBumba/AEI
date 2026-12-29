# PROJECT_STATUS — Estado real do AEI

> **Regra fundamental:** nada é marcado como concluído apenas por ter sido planeado ou gerado sem teste. Cada linha deve refletir evidência verificável (código executado, teste passado, decisão documentada).
> Última atualização: 2026-12-27 (write-side: `ReviewValidationCommand` + `MonitorTarget` + ingestão documental `RegisterDocument`/`AddDocumentVersion` — Admin|Operator auditados)

## Resumo

O AEI está em **fase de implementação**. O novo backend Clean Architecture + CQRS (`apps/backend/src/`, solution `AEI.sln`) já cobre **Identity, Outbox/Inbox, Electoral (read + ingestão versionada), Signals (read), Research (Research Desk completo), Predictions (read — previsões/sondagens/backtests com incerteza+disclaimer), Knowledge (read — documentos/fontes/claims com proveniência), Territorial (read — unidades/vigências/mappings), Governance (read — auditoria Admin|Operator, publicação, RBAC), People (read — pessoas/mandatos/coligações), Timeline (read — eventos/declarações/propostas/marcos), Knowledge ops (read — extrações/fila de validação/políticas de fontes), **AuditBehavior** (comandos → AuditLogs atómico) e mensageria** — adapter MassTransit (RabbitMQ publish + Kafka rider) com o **primeiro consumer real** (`aei.social.raw.v1` → `SocialPublications`, idempotente Inbox + dedup) e **task queues RabbitMQ + DLQ** (`aei.ingest.validate` → `ValidationRecord`, `aei.territory.resolve` → `MentionTerritoryLink` só com evidência, `aei.analytics.aggregate` → recompute `AttentionMetric` (national/province/entity), **`aei.nlp.{entities,sentiment,topics}`** → `ContentAnalysis` + `PublicationEntityLink` via `IAiGateway`, **`aei.embed.index`** → `TextEmbedding` (document|publication, modelo gravado), **`aei.predict.run`** → `PredictionRun`/`Estimate`/`Scenario` (modelo `aei-attention-v0` v0.4 — port do predict.py, incerteza+prior+sondagem), `DeadLetterFilter` → `aei.dlq.*` após retries, filas DLQ declaradas no arranque, **task queues seriais** (`ConcurrentMessageLimit=1` — dedup check-then-insert), **`PipelineScheduler`** (triggers periódicos de `analytics.aggregate`+`predict.run`), **`PredictionBacktester`** (backtest.py+calibrate.py pós-run → `BacktestResults` `mae`/`rmse`/`acc_top2`/`poll_weight_suggestion` — fecha o ciclo de calibração do w_poll)) — **160/160 testes de integração aprovados** (Testcontainers Postgres + host mínimo do login admin interino). O backend legado (`apps/backend/AEI.Api`, BD `aei`) continua a correr em paralelo. A coleta de redes sociais tem **estrutura implementada e testada**, mas nenhuma plataforma está integrada — todas dependem de credenciais/aprovação. Verificação de runtime Docker **concluída 2026-12-27** (RUNBOOK §3: postgres/kafka/rabbitmq/redis/tools/IA/portal/admin verificados; MinIO no perfil `storage` aguarda `docker login`, Ollama = instância do host); backup+restauro validados (`scripts/backup.sh`).

## Produto (definido)

- **Plataforma de inteligência eleitoral preditiva** (v1.3): coleta de sinais de redes sociais/internet como fonte primária + base histórica + portal público + Research Desk + previsões com incerteza — **sem login público**; administração com login.
- Menções ≠ votos; localização de publicação ≠ localização do autor; previsões nunca apresentadas como resultados oficiais.
- Plano de 9 entregas em `docs/product/MVP_SCOPE.md`.

## Estado por área

| Área | Estado | Evidência / notas |
|---|---|---|
| Produto / especificação | **Definido** | v1.3 em `docs/product/` — visão preditiva + sinais |
| Arquitetura | **Aprovada e documentada** | Arquitetura distribuída oficial (8 camadas); ADRs 0001–0010; Kafka+RabbitMQ via MassTransit |
| Backend (.NET 10) | **Implementado (parcial)** | Legacy API a correr + nova solution `apps/backend/AEI.sln` (Clean Arch + CQRS): Identity, Outbox/Inbox, Electoral read + **ingestão versionada** (`POST /api/v1/electoral/results`, supersedes), Signals read (`/api/v1/signals/*`), **Research Desk** (`/api/v1/research/{ask,gaps,web}` — RAG portado, IA via `AiProviders`/Ollama/Gemini/Pollinations), **Predictions** (read + **`POST /polls`** — registo de sondagem+resultados com metodologia obrigatória, âncora do predict.run — incerteza+disclaimer sempre), **Knowledge read** (`/api/v1/{documents,sources,claims}` — proveniência obrigatória), **Territorial** (read + **write do catálogo versionado** — `POST /units`, `/versions`, `/versions/{id}/close`, `/mappings`; vigências append-only sem sobreposição, Admin|Operator auditado), **Governance** (read + **`POST /publication-status`** — máquina draft→review→published|archived append-only com autor, Admin|Operator auditado; auditoria Admin|Operator, RBAC), **People read** (`/api/v1/{people,parties/{id}/history,coalitions}` — Person≠Candidacy≠cargo), **Timeline read** (`/api/v1/{events,statements,proposals,elections/*}` — proveniência por afirmação), **Knowledge ops** (`/api/v1/{extractions,validations,document-sources,source-policies,source-collections,source-history}` — validações Admin|Operator + **`POST /validations/{id}/review`** — decisão do revisor auditada + **`POST /documents` + `POST /documents/{id}/versions`** — ingestão documental com versões imutáveis + **`POST`/`PUT /sources` + `PUT /sources/{id}/policy` + `POST /sources/{id}/{collections,history}`** — catálogo de fontes, políticas upsert e trilha de proveniência (auto `added`/`updated`/`policy_change` + registo manual) + **`POST /extractions`** — extracções sobre versões com `ModelVersion`, Admin|Operator auditado), **Signals targets** (`/api/v1/signals/targets` read + **`POST`/`PUT`** — gestão dos alvos dos coletores + **`POST /collection-runs` + `/{id}/complete`** — registo/fecho de corridas do pipeline, Admin|Operator auditado), **AuditBehavior** (todo o comando → `AuditLogs` com actor/resource, commit atómico), **task queues + DLQ** (`aei.ingest.validate` + `aei.territory.resolve` + `aei.nlp.{entities,sentiment,topics}` + `aei.embed.index` + `aei.analytics.aggregate` + `aei.predict.run` workers reais (8/8 filas §3) + `DeadLetterFilter`/`aei.dlq.*` + fan-out pós-ingestão/pós-validação, consumers seriais por fila + `PipelineScheduler` com triggers periódicos); `dotnet build` 0 erros; **160/160 testes de integração**. Migração `AddElectoralResultVersioning` aplicada na BD `aei` (2026-12-27) |
| Frontend (React+TS) | **Implementado (portal + admin)** | Portal `aei-web` (24/24 rotas §3.1, busca global, mapa P5, QA 27/27) + área administrativa `aei-admin` (`/admin/*` §3.3, layout InfraControl verbatim, login `POST /api/admin/login` HMAC interino, QA E2E 41/41); `npm run build` + `oxlint` OK em ambos |
| Serviço de IA (Python/FastAPI) | **Implementado (esqueleto + coletores)** | `pytest` 11 passed; módulo `aei_collectors` com 4 coletores, normalização, catálogo, scheduler, eventos Kafka |
| Autenticação | **Implementado (admin)** | Identity (Guid) + roles Admin/Operator/Viewer + `/api/v1/auth` + bootstrap admin; escopo MVP: somente admin. Interino: `aei-admin` autentica no legado via `POST /api/admin/login` (HMAC, env `Admin__*` — ADR 003) até migrar ao cookie Identity |
| Área pessoal / login público | **Fora do MVP** | — |
| PostgreSQL + PostGIS + pgvector | **Configuração pronta** | Compose + init script; runtime não verificado (pull de imagens falhou no ambiente) |
| MinIO | **Configuração pronta** | Compose; runtime não verificado |
| Redis | **Configuração pronta** | Compose; cache-aside apenas |
| RabbitMQ / MassTransit | **Implementado (novo backend)** | `MassTransitEventBus` (IEventBus→RabbitMQ) + Kafka rider `aei.social.raw.v1`→`SocialPublications` + task queues `aei.ingest.validate`→`ValidationRecord`, `aei.territory.resolve`→`MentionTerritoryLink`, `aei.nlp.{entities,sentiment,topics}`→`ContentAnalysis`+`PublicationEntityLink` (IA via `IAiGateway`), `aei.embed.index`→`TextEmbedding` (document|publication), `aei.analytics.aggregate`→`AttentionMetric`, `aei.predict.run`→`PredictionRun`+`Estimate`+`Scenario` (aei-attention-v0 v0.4) + **backtest/calibração automática** (`PredictionBacktester` → `BacktestResults`) com `IPipelineTasks`/fan-out; consumers seriais (`ConcurrentMessageLimit=1`); DLQ `aei.dlq.*` declaradas + `DeadLetterFilter` pós-retries; gate `Messaging:Enabled`; **verificado com Testcontainers RabbitMQ** (ainda não no runtime Docker do host — B8) |
| Kafka | **Implementado (novo backend)** | Consumer real `aei.social.raw.v1`→`SocialPublications` (grupo `aei-ingest-group`); tópicos `aei.social.*` do contrato Python; sem runtime |
| Fontes de dados (redes sociais) | **Leitura via API nova; coleta não integrada** | `Signals` CQRS expõe `SocialPublications`/`ContentAnalyses`/`AttentionMetrics`/`CollectionRuns` (dados reais da BD legada); coletores Python estruturados; **0 plataformas com credenciais** — dependem de B6/aprovações; TikTok = acesso restrito |
| Modelo preditivo | **Parcial (execução v0.4)** | ADR 0009 aceite; Entrega 8 — Predictions read + worker `aei.predict.run` executa `aei-attention-v0` v0.4 (atenção pop-ponderada + prior 2022 + âncora sondagem, port do predict.py) → runs/estimativas/cenários append-only com incerteza; **treino ML (camada 3) por implementar** — backtest+calibração automática já corre pós-run (ports de backtest.py/calibrate.py → `BacktestResults`; `poll_weight_suggestion` alimenta o w_poll das runs seguintes) |
| Kubernetes | **Adiado** | ADR 0008 com gatilhos objetivos |
| Infraestrutura (Docker, observabilidade, deploy) | **Parcial** | Compose válido; observabilidade (OTel/Prometheus/Grafana) documentada, não implementada |
| Testes | **Implementado** | pytest 11 passed; builds OK; **160/160 testes de integração .NET** (Testcontainers `postgres:17-alpine` + `rabbitmq:3-alpine`, `TESTCONTAINERS_RYUK_DISABLED=true`) |
| Documentação | **Em curso** | Sincronizada com roadmap de 9 entregas |

## Entregas do MVP

Ver `docs/product/MVP_SCOPE.md` §3 — Entrega 1 concluída com ressalvas; Entrega 2 em curso; Entrega 7 com estrutura adiantada.

## Bloqueios abertos

| ID | Bloqueio | Responsável |
|---|---|---|
| B1 | Repositório/pacote incompleto neste clone (`codigo-base/`, `repositorio/` e vários docs não estão versionados aqui) | Paulo |
| B5 | Fonte oficial dos resultados eleitorais (CNE) — **bloqueia Entrega 2** | Paulo |
| B6 | Aprovações de API das plataformas (Meta, X, YouTube, TikTok) — **bloqueia Entrega 7** | Paulo |
| B7 | Política de consentimento / privacidade | Paulo — Entrega 5 e pós-MVP |
| B8 | ~~pull de imagens falhou~~ **mitigado 2026-12-27** — `docker compose up -d` não falha mais (minio/ollama em perfis `storage`/`ai`); runtime verificado no RUNBOOK §3; restauro provado. MinIO continua a exigir `docker login` para o primeiro pull | Ambiente |
| B9 | Sede da província de Cubango por confirmar oficialmente (Lei 14/24) | Verificação |

## Critérios para marcar algo como "concluído"

- Código existe no repositório e foi executado com sucesso.
- Testes relevantes passam (e resultados são registados).
- Decisões de arquitetura relevantes têm ADR aprovado.
- Progresso datado registado em `docs/project-progress/`.
