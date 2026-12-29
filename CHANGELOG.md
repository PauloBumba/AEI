# Changelog

Todas as alterações notáveis do projeto AEI são documentadas aqui.
Formato baseado em [Keep a Changelog](https://keepachangelog.com/).

### Changed (Frontend — reescrita visual completa do portal aei-web: grandeza editorial, 2026-12-28)
- **Directiva**: crítica do utilizador ("layout merda, cores merda, gráficos merda, header merda, letras merda, tudo slop de IA") → recriação da linguagem visual com pesquisa de referência (SPIEGEL, FT Visual Vocabulary, Swiss Abstimmungsdashboard, BBC Elections, prémios IIB) — manutenção da direcção dark+dourado aprovada, mas com **ouro disciplinado como sinal, nunca como textura**.
- **Tipografia editorial** — nova fonte de display **Fraunces Variable** (`@fontsource-variable/fraunces`, eixos wght 100–900) para h1/h2/h3, `.aei-display`, `.aei-pagehead h1`, `.aei-stat-value`, títulos de painel, marca e anos; corpo passa a Inter a **15.6px** (era 14.4px) com escala reajustada (`--aei-fs-h1: 1.75rem`, `h2: 1.3rem`, `h3: 1.05rem`, `sm: 0.875rem`); **piso tipográfico 0.75rem em todo o portal** — varrimento programático de 143 ocorrências inline abaixo do piso (0.62–0.74rem) nas 21 páginas/componentes.
- **Cor disciplinada** (Colour=Signal) — kickers deixa de ser dourados (texto `--aei-muted`, só o filete é ouro); removidos glow dourado do `.aei-pagehead`, sheen do `.aei-panel`, motto dourado do rodapé, ícones coloridos aleatórios dos KPIs (marcador de ouro único) e acentos dourados em cartões/links de acção (`.aei-link` branco → ouro só no hover); mantidos como sinal: nav activa, `.pct`, takeaways, chips activos, timeline, selo, botões primários, séries principais de gráfico. Superfícies aprofundadas (`#05070a`/`#0b0e14`/`#131822`) com contraste de plano real.
- **Header reconstruído** (`Layout.tsx`) — uma fila, marca com wordmark Fraunces, nav **sem ícones** e sem uppercase minúsculo (0.875rem, `weight 550`), indicador activo = **ouro + filete único** (eliminado o pill duplo); rodapé com marca serifada, motto neutro e links a 0.9rem.
- **Hero** — `.aei-display` a `clamp(2.5rem, 5.2vw, 4rem)` Fraunces 540, padding ampliado, herostrip/kbd/legenda sem ouro decorativo; banda escura mantida em ambos os temas (tokens `.aei-heroband` reafirmados).
- **Componentes** — painéis `radius 10` sem sheen com mais respiro (`padding 1.4/1.5rem`), `.aei-state` **sólido** (deixou de ser `dashed` "inacabado"), tabelas com `thead` 0.75rem `muted` e células 0.9rem, chips de contorno com hover dourado, cartões sem lift mas com seta a ouro no hover, anos e estatísticas serifados; `theme.ts` (`micro` 0.75rem, `card/panelDark` radius 10).
- **Gráficos** — séries: **1.º lugar ouro + 2.º lugar azul** (era azul+verde genérico), barras de ranking/partidos a ouro, ticks e legendas a 12px, labels de valor a 11px, donut de cenários ouro/azul/cinza; KPIs sem tons coloridos por ícone.
- **Verificação** — `npm run build` ✓ · `oxlint` ✓ · **QA portal 36/36** · **QA admin 41/41** · lint visual programático 18 rotas **ALL CLEAN** (overflow, clip, h1 único, contraste ≥3.0, `.pct` dourado) · contraste medido: nav activa 5.32:1 (claro) / 10.99:1 (escuro), h1 15.5:1, deck 8.0:1 · tema escuro por omissão confirmado (`data-theme=dark`) e tema claro verificado.

### Added (Backend — write-side People + Timeline, 2026-12-28)
- **People write-side** (`/api/v1`, POSTs em `PeopleController`, Admin|Operator + `IAuditableRequest` + invalidação `people`) — desbloqueia `/admin/pessoas`/`/admin/partidos`:
  - `POST /people` — `RegisterPersonCommand`: nome obrigatório, slug único CI→409, `birthDate` não futura; Person ≠ Candidacy ≠ cargo
  - `POST /people/{id}/mandates` — cargo+período; pessoa/eleição/unidade territorial validadas (404), `endedAt ≥ startedAt`
  - `POST /people/{id}/memberships` — vínculo temporal pessoa↔partido
  - `POST /people/{id}/candidacies` — candidatura formal; status ∈ `registered|approved|rejected|elected|withdrawn`; partido/coligação validados
  - `POST /people/{id}/biography` + `POST /people/{id}/positions` — secções biográficas e posições políticas datadas com fonte
  - `POST /parties/{id}/history` — `founded|fusion|split|rename|dissolved` com **fonte obrigatória**
  - `POST /coalitions` — coligação + membros na mesma UoW (fixup EF atribui `CoalitionId` real — mesmo padrão `Document.Versions`)
- **Timeline write-side** (`TimelineController`, Admin|Operator + auditado + invalidação `timeline`) — desbloqueia `/admin/acontecimentos`/`/admin/eleicoes`/`/admin/claims`:
  - `POST /elections/cycles` — ciclo com `startYear ≤ endYear`
  - `POST /elections/rounds` + `POST /elections/timeline` — rondas (number ≥ 1) e marcos oficiais datados; eleição → 404
  - `POST /events` — acontecimento datado com fonte + `territoryCode` validado; `links[]` (`entityType`/`entityReference`/`role`) entram via `EntityLinks` — fixup atribui `EventId` real
  - `POST /statements` — declaração ligada a pessoa/candidatura/fonte (todas validadas → 404)
  - `POST /proposals` — proposta ligada a candidatura/partido/eleição; `sourceClaimIds[]` validados contra `SourceClaim` (proveniência obrigatória) — fixup atribui `ProposalId` real
- **Ports** — `IPersonRepository` +`Exists/Add`; novos `IMandate/IPartyMembership/IElectionCandidacy/IBiographySection/IPoliticalPosition` write ports; `ICoalitionRepository.FindByIdAsync`; `IElectionRepository.ExistsAsync`, `IPartyRepository.ExistsAsync`, `ICandidacyRepository.ExistsAsync`; `ISourceClaimRepository.ExistsAsync`; todos os repos registados no DI.
- **Fix de infra de testes** — suite passa a correr **sem paralelização** (`CollectionBehavior(DisableTestParallelization)`): as fixtures partilhada e de rate-limit passam a connection string à app via env vars de processo — com colecções paralelas uma lia a env da outra (contentor errado ou variável já limpa → `DefaultConnection not found`). A factory de rate-limit agora define/limpa as suas próprias env vars em `InitializeAsync`/`DisposeAsync`.
- **Testes** — +7 (`PeopleCommandTests` 4 + `TimelineCommandTests` 3): fluxos completos com fixup de FKs provado em BD, todos os erros (404/400/409), 401 anónimo/Viewer, `Operator` ok. **Total: 188/188.**

### Added (Backend — sessões de utilizador + refresh token + auto-serviço, 2026-12-28)
- **`UserSession`** (Domain/Entities, port do InfraControl ADR-018/020) — cada login cria sessão com refresh token (só o **SHA-256 hex** persiste, índice único) e dois prazos: **deslizante** estica a cada refresh, **absoluto** é o teto que o deslizante nunca ultrapassa (correcção semântica: no original o cap era verificado ao contrário). Domain events `UserSessionStarted/Refreshed/Revoked` → Outbox na mesma transação.
- **`POST /api/v1/auth/refresh`** — roda o refresh token (**uso único**: o hash é substituído, replay → 401), estica `ExpiresAt` até ao teto, re-emite o cookie; rate limit `auth`.
- **`POST /api/v1/auth/logout`** — revoga a sessão do refresh token (body) ou a sessão actual (sid do cookie); cookie morre junto.
- **`PUT /api/v1/auth/profile`** — autoedição do `displayName`; cookie re-emitido com a claim actualizada preservando `sessionId`.
- **`GET /api/v1/auth/me`** — agora devolve `sessionId`.
- **`/api/v1/auth/sessions`** (`SessionsController`, qualquer role autenticada gere as PRÓPRIAS): `GET` lista (actual marcada), `GET/{id}`, `DELETE/{id}` (actual → sign-out junto), `DELETE/others` ("sair de todos os outros"); sid alheio/inexistente → mesmo 404 (sem oráculo).
- **`ActiveSessionMiddleware`** — depois do `UseAuthentication`: cookie autenticado só vale enquanto a `UserSession` estiver activa (claim `sessionId`, verificada via `IActiveSessionReader` — cache `CheckInterval` 30s → banco). Revogada/expirada/sem sid → sign-out + 401 **na hora**. `ISessionService`/`IActiveSessionReader`/`SessionService`/`ActiveSessionReader` em Infrastructure; revogação grava o check `Revoked` no cache (a "segunda escrita" do ADR-020).
- **Suspensão admin passa a revogar TODAS as sessões** do utilizador (`SuspendUserCommand` → `ISessionService.RevokeAllAsync`) — antes o cookie do suspenso sobrevivia até ao `ExpireTimeSpan`.
- **Config** — `Identity:Session` em appsettings (`SlidingLifetime` 12h, `AbsoluteLifetime` 30d, `CheckInterval` 30s).
- **Testes** — +9 (`SessionIntegrationTests`): login→refreshToken+sessionId, rotação com replay→401, refresh inválido→401, logout por token revoga só essa sessão, list/revoke-others mantém actual, revoke actual mata cookie, sid alheio→404, profile actualiza `/me`, suspensão revoga sessão viva na hora. **Total: 181/181.**

### Added (Backend — convites replicados do InfraControl + gestão de contas admin + rate limiting, 2026-12-28)
- **Registo anónimo eliminado** (SECURITY_ARCHITECTURE §2 / ADMIN_PANEL_SPEC §4.5) — `POST /api/v1/auth/register` **removido**; contas só nascem via convite em **dois passos** replicando o padrão InfraControl (`Invitation`/`InvitationRole`): `accept` → `activate` (só este define password e activa a conta).
- **`UserInvite` reescrito** (Governance) — máquina de estados `Pending → Accepted → Activated | Rejected | Expired | Cancelled` (`InviteStatus` + `UserInviteRole` join multi-role); token base64url 32 bytes, só o **SHA-256 hex lowercase** persiste (`FixedTimeEquals` na comparação); `expiresInDays` clamp 1–30; URL de aceite `{Identity:PublicBaseUrl}/invitations/{id}?token={token}`; e-mail enviado **antes** do persist (sem convites órfãos pendentes).
- **Endpoints públicos** (`InvitationsController`, `/api/v1/invites`, `AllowAnonymous` + rate limit `public`):
  - `GET /{id}?token=` — preview (email/masked roles/estado)
  - `POST /{id}/accept` — valida token+e-mail, provisiona conta **inactiva** (`ProvisionInactiveAccountAsync`) → `accepted`
  - `POST /{id}/activate` — `password`+`displayName`, define password e activa → `activated`
  - `POST /{id}/reject` — rejeição terminal
- **`/api/v1/users`** (`AdminUsersController`, tudo **Admin** + `IAuditableRequest`):
  - `GET /users` — contas (sem password hash); `POST/GET /users/invites`; `PUT /users/invites/{id}/roles` (só pending, replace físico); `POST /users/invites/{id}/rotate-token` (rotação mata o token antigo); `POST /users/invites/{id}/cancel` (era `revoke`); `POST /users/{id}/suspend|reactivate` (lockout Identity; self-suspend e último-admin → 409)
- **Ports/infra** — `IUserInviteRepository` (inclui `RoleAssignments`), `IUserAccountDirectory`, `IUserAccountProvisioner` (`ProvisionInactiveAccountAsync` + `SetPasswordAndActivateAsync`), `IIdentityEmailSender` (logging — SMTP pendente); `IdentityAuthenticationService` reduzido a login-only.
- **Rate limiting** (SECURITY_ARCHITECTURE §4) — `AddRateLimiter`, partição por IP, janela fixa 1min, 429:
  - política **`auth`** (20/min) em `POST /auth/login`
  - política **`public`** (300/min) nos controllers de leitura/pesquisa + `/api/v1/invites`
  - configurável em `RateLimiting:*` (appsettings.json)
- **Testes** — 172/172: `AuthenticationIntegrationTests` reescritos para o fluxo de convite (preview/accept/activate/reject, activate-antes-de-accept→409, token errado→401, preview token errado→404); `AdminUserManagementTests` +8 (ciclo de vida completo, multi-role, SetRoles→role aplicada na activação, RotateToken→token antigo morre, cancel→409, suspend/reactivate, self/unknown, 401 anónimo/Viewer, validações 400/409); `RateLimitIntegrationTests` (factory dedicada, limites 3/4 → 429 exacto).
- **Notas de implementação** — schema `UserInvite`/`UserInviteRole` mudou (`EnsureCreated` → BD de dev recriar); roles do convite normalizadas via `InviteRules.NormalizeRoles` (Admin|Operator|Viewer, dedup, obrigatório); `RegisterUserRequest`/`RegisterAsync` eliminados.

### Changed (Frontend — redesign editorial das páginas interiores do portal aei-web, 2026-12-27)
- **Sistema unificado em todas as rotas públicas** — o craft da home (2.ª ronda) estendeu-se às 19 páginas do portal, sem inventar rotas nem dados e mantendo verbatim os estados honestos §6.1 ("Sem dados carregados", "atenção ≠ intenção de voto"):
  - **`Layout.tsx`** — cabeçalho com bloco de marca + motivo "OBSERVATÓRIO · SABER · MEDIR · PREVER", nav com indicador dourado (`.aei-nav-link.active`), botão de tema com `aria-label`; **rodapé institucional** em 3 colunas (marca+motto+disclaimer de honestidade, Explorar, Inteligência+Transparência) com barra inferior (data + estado da API).
  - **`PageShell.tsx`** — cabeçalho editorial: kicker com filete, h1 display, lede (`.aei-lede`) e `.aei-pagehead-meta` (meta à esquerda, actions à direita).
  - **`States.tsx`** — `Panel` passa a usar `.aei-panel` (índice, sheen, hover) com kicker opcional; remove import obsoleto.
  - **Páginas** — `Resultados`, `História`, `Eleições`, `Geografia`, `Partidos`, `Candidatos`, `PartidoDetalhe`, `CandidatoDetalhe`, `Pesquisas`, `Previsões`, `Sinais`, `Research`, `RoadmapPages` (Documentos/Acontecimentos/Indicadores/2027/*), `Static`, `Ciclo2027`: painéis `.aei-panel`, tabelas `.aei-table` (thead sticky, hover, `.num/.rank/.pct`), chips `.aei-chip[aria-pressed]`, barras de filtro `.aei-filterbar`+`.aei-select`, cartões `.aei-card`, estatísticas `.aei-stat` (marcador de tom + valor display), linha do tempo `.aei-timeline` (cronologia 2027), takeaways `.aei-takeaway` **derivados apenas de dados reais** (líder nacional, campo de sondagem mais recente, run de previsão com intervalo, maior engajamento, cobertura territorial).
  - Semântica acessível: `scope="col"` em todos os `th`, legendas em tabelas, `aria-pressed` nos filtros, headings h1→h2→h3.
- **Correcções** — `maxWidth: "46ch"` (literal `46ch` sem aspas quebrava o `tsc`); imports obsoletos (`table/td/th/cardL`) removidos; `micro` locais substituídos por estilos inline/kickers.
- **Refinamento por inspecção visual (3.ª ronda)** — correcções derivadas da crítica aos screenshots:
  - **Mapa da Geografia** deixa de ser um bloco cinza morto: mosaico tonal alternado (`--aei-fill-a/b`), traço próprio (`--aei-geo-stroke`, `non-scaling-stroke`), hover dourado, **selecção em ouro sólido com glow** (`drop-shadow`), tooltip nativo `<title>` por região e anel de foco UA suprimido no `:focus` (o Chrome pintava um rectângulo 5px `auto` ao clicar — verificado com `getComputedStyle`); teclado mantém indicador via `:focus-visible`.
  - **Aside da Geografia** deixa de esticar para a altura do mapa (`height: auto` — `.aei-panel` tem `height:100%`, medido a 765px vs ~460px de conteúdo).
  - **Resultados · tabela provincial agrupada**: nome da província só na 1.ª linha do grupo (restantes com `aei-vh` para a11y), separador de grupo (`.group-start`), sigla do partido em dourado — deixa de repetir "Bengo" 5×.
  - **Previsões · coluna "Base" limpa**: só o âmbito (`34 pubs/6 prov`) + badge `sondagem`; nota completa (`w_poll`, `atenção≠voto`) passa para `title` + nota de rodapé — eliminado ruído repetido por linha.
  - **`.pct` em tabelas** passa a dourado (`--aei-accent-text`) — o número-chave de cada tabela é o sinal cromático.
- **Refinamento de 4.ª ronda (2026-12-28)** — correcções da continuação da inspecção visual:
  - **História · tabela nacional**: linhas passam a `white-space: nowrap` e a coluna Partido mostra só a sigla dourada — "João Manuel Gonçalves Lourenço" deixava de quebrar em 3 linhas no painel estreito (alturas de linha verificadas: 42/43px uniformes).
  - **Sinais · rótulo honesto**: o painel dizia "Pipeline · janela 7 dias" mas `/api/pipeline/status` devolve **totais acumulados** (`CountAsync()` sem filtro de janela) — passa a "Pipeline · acumulado desde o início"; o empty state deixa de parecer contraditória ("Nenhuma publicação na janela móvel de 7 dias — os totais do painel acima são acumulados…").
  - **Tema claro · banda hero**: a banda do hero mantém gradiente escuro no tema claro, mas os tokens dentro dela viravam para valores claros (kicker `#8a6508` → 2.96:1, kbd/motto → 2.91:1). Nova classe `.aei-heroband` redeclare os tokens de superfície escura dentro da banda (`--aei-text/muted/faint/accent-text/accent-soft`) — **0 falhas <4.5:1** no hero em tema claro (o selo AEI mantém texto escuro sobre ouro próprio, ~7:1).
- **Verificação** — `npm run build` ✓ · `oxlint` ✓ · **QA portal 36/36** · **QA admin 41/41** (apps separadas) · lint visual programático das 18 rotas (overflow horizontal, texto cortado, painéis vazios, contagem h1, contraste, `.pct` dourado) **ALL CLEAN** · 18 screenshots full-page validados (PNG decode + dimensões) com **0 erros de consola** em `/tmp/opencode/portal-shots/` + testes interactivos do mapa (selecção, outline `3px none`, 18 regiões) e medição do aside.

### Added (Backend — `RecordExtraction`: extracções sobre versões de documento, 2026-12-27)
- **`POST /api/v1/extractions`** — regista resultado de extracção (`text|entities|tables|...`) sobre uma `DocumentVersion`. Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `knowledge`.
- **`RecordExtractionCommand`** — `extractionType` normalizado obrigatório; `documentVersionId` validado (404); **`resultJson` tem de ser JSON válido** quando fornecido (parse `JsonDocument` → 400); `modelVersion` regista o modelo produtor (reprodutibilidade, como o domínio exige).
- **Ports/repos** — `IExtractionRepository` +`Add`; `IDocumentRepository` +`FindVersionAsync`.
- **Knowledge ops write-side completo** — documents, versions, sources, policies, collections, history, validations e agora extractions têm comandos.
- **Testes** — +4 em `ExtractionCommandTests`: extracção com tipo normalizado + `ModelVersion` + FK correcta, erros (404/400 tipo/JSON inválido), 401 anónimo/Viewer, `AuditLog`. **Total: 160/160 aprovados.**

### Added (Backend — `ChangePublicationStatus`: máquina de estados de publicação, 2026-12-27)
- **`POST /api/v1/governance/publication-status`** — muda o estado de publicação de um registo arbitrário (`entityType`+`entityId`). Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `governance`.
- **Máquina de estados DOMAIN_MODEL §7** — `draft→review→published|archived`, transições enforceadas:
  - `draft` → `review|archived` · `review` → `published|draft|archived` · `published` → `archived|draft` · `archived` → `review`
  - **Sem registo = `draft` implícito** — a máquina aplica-se também ao primeiro registo: `published` directo → 409 ("nada é publicado sem passar por revisão")
  - Transição ilegal → 409 com as permitidas na mensagem
- **Append-only** — cada mudança é um NOVO `PublicationStatusRecord` datado; `ChangedBy` vem do `ICurrentUserContext` (nunca do cliente); histórico nunca é UPDATE.
- **`IPublicationStatusRepository`** — +`GetLatestStatusAsync` (ordenado por `ChangedAt`+`Id`)/`Add`.
- **Fix de teste** — `GovernanceIntegrationTests.PublicationStatus_Public_OrderedDesc_WithFilters` era frágil à BD partilhada: query sem filtro + `AnyAsync()` de tabela no seed. Agora filtra por `EntityType="Document"` e o seed é idempotente por entrada.
- **Testes** — +4 em `PublicationStatusCommandTests`: ciclo draft→review→published→archived (3 registos append-only com autor), transições ilegais + inputs inválidos, 401 anónimo/Viewer, `AuditLog`. **Total: 156/156 aprovados.**

### Added (Backend — `RegisterPollingSurvey`: sondagens com resultados (âncora do predict.run), 2026-12-27)
- **`POST /api/v1/polls`** — regista sondagem pública + resultados na mesma unidade de trabalho. Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida caches `polls`+`predictions`.
- **`RegisterPollingSurveyCommand`** — `pollster` obrigatório; **`methodology` obrigatória** — só entram sondagens com metodologia documentada (DOMAIN_MODEL.md §9); `fieldworkEnd ≥ fieldworkStart`; `sampleSize > 0`; cada resultado com `percentage` ∈ [0,100] e `candidacyId` validado (404); `marginOfError`/`sourceReference` opcionais.
- **Resultados via navegação** — entram por `survey.Results.Add(...)` porque `survey.Id` é 0 pré-commit; fixup EF atribui `SurveyId` real no commit (mesmo padrão de `Document.Versions`/`DataSource.UpdateHistory` — o teste prova `SurveyId` correcto).
- **`IPollingRepository`** — +`CandidacyExistsAsync`/`Add`.
- **Ciclo preditivo completo** — as sondagens registadas por este comando são exactamente o que o `predict.run` consome como âncora de calibração (`PollAnchor`) e o que o `PredictionBacktester` usa para `poll_weight_suggestion`.
- **Testes** — +4 em `PollingSurveyCommandTests`: survey+2 resultados (fixup `SurveyId`, candidatura real), todos os erros (metodologia/pollster/datas/amostra/percentage/candidacy), 401 anónimo/Viewer, `AuditLog`. **Total: 152/152 aprovados.**

### Added (Backend — catálogo territorial write-side: unidades, vigências e mappings, 2026-12-27)
- **`POST /api/v1/territory/units`**, **`POST /api/v1/territory/versions`**, **`POST /api/v1/territory/versions/{unitId}/close`**, **`POST /api/v1/territory/mappings`** — gestão do catálogo geográfico versionado (DOMAIN_MODEL.md §5). Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `territory`.
- **`RegisterGeographicUnitCommand`** — `level` ∈ `province|municipality|commune|city|locality` (normalizado); código único CI → 409; `parentId` tem de existir **e estar num nível estritamente acima** (hierarquia `LevelOrder`); parent opcional — unidade pode existir não enquadrada (honesto).
- **`RegisterTerritoryVersionCommand`** — abre vigência `[ValidFrom, ValidTo)`; **sobreposição com vigência existente → 409** (geografia é append-only — nunca duas versões cobrem a mesma data); `ValidTo ≤ ValidFrom` → 400.
- **`CloseTerritoryVersionCommand`** + **`TerritoryVersion.Close()`** (novo método de domínio) — fecha a vigência aberta (`ValidTo` nula); só uma versão aberta pode ser fechada e só uma vez; é o passo obrigatório antes de abrir a sucessora.
- **`RegisterTerritorialMappingCommand`** — `mappingType` ∈ `admin_change|merge|split|rename`; `fromCode ≠ toCode` (CI); códigos não exigem existir como unidade — mappings referenciam códigos de épocas que podem não estar no catálogo actual.
- **Ports/repos** — `IGeographicUnitRepository` +`ExistsByCodeAsync`/`Add`; `ITerritoryVersionRepository` +`FindOpenVersionAsync` (tracked)/`Add`; `ITerritorialMappingRepository` +`Add`.
- **Testes** — +4 em `TerritoryCommandTests`: fluxo completo unit→version→overlap 409→close→successor→mapping, todos os erros (dedup CI/level/pai/mapping/404s/sem-vigência-aberta), 401 anónimo/Viewer, `AuditLog`. **Total: 148/148 aprovados.**

### Added (Backend — `CollectionRun` write-side: registo e fecho de corridas do pipeline, 2026-12-27)
- **`POST /api/v1/signals/collection-runs`** + **`POST /api/v1/signals/collection-runs/{id}/complete`** — registo operacional das corridas de coleta social (operador ou coletor reporta estado ao dashboard `/signals/pipeline`). Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `pipeline-status`.
- **`RecordCollectionRunCommand`** — `collectorName` obrigatório; `status` ∈ `running|ok|failed|requires_credentials` (default `running`); plataforma tem de existir (404); `targetId` validado — existe **e pertence à mesma plataforma** (400 caso contrário); contadores ≥ 0; `finishedAt` não futura.
- **`CompleteCollectionRunCommand`** + **`CollectionRun.Complete()`** — transição única `running` → terminal (`ok|failed|requires_credentials`); `FinishedAt=UtcNow`; segunda tentativa → 409 via `InvalidOperationException`.
- **`ICollectionRunRepository`** — nova porta (`FindByIdAsync` tracked + `Add`); registo em `DependencyInjection`.
- **Testes** — +4 em `CollectionRunCommandTests`: record running→complete ok com contadores, validações (plataforma/alvo/campos), transição terminal (não-terminal→400, inexistente→404, re-fecho→409, `requires_credentials`), 401 anónimo/Viewer. **Total: 144/144 aprovados.**

### Added (Backend — `SourceCollection`/`SourceUpdateHistory` write-side + auto-histórico do catálogo, 2026-12-27)
- **`POST /api/v1/sources/{id}/collections`** + **`POST /api/v1/sources/{id}/history`** — registo de execuções de coleta e de entradas manuais no histórico de proveniência das fontes. Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `knowledge`.
- **`RecordSourceCollectionCommand`** — `status` ∈ `running|success|partial|failed` (normalizado), `itemsCollected` ≥ 0, `finishedAt` não pode ser futura; fonte inexistente → 404; `StartedAt=UtcNow`.
- **`RecordSourceHistoryCommand`** — `changeType` ∈ `added|updated|removed|policy_change`; fonte inexistente → 404; `At=UtcNow`.
- **Auto-histórico do catálogo** — `RegisterDataSourceCommand` → `added`, `UpdateDataSourceCommand` → `updated`, `SetSourceAccessPolicyCommand` → `policy_change` escrevem `SourceUpdateHistory` na mesma transação (trilha de proveniência automática, não só manual).
- **`DataSource.UpdateHistory`** — navegação de coleção adicionada (mapeamento `WithMany(s => s.UpdateHistory)`); o registo `added` entra via `source.UpdateHistory.Add(...)` porque `source.Id` é 0 pré-commit — fixup EF atribui a FK real (mesmo padrão de `Document.Versions`).
- **Ports/repos** — `ISourceCollectionRepository`/`ISourceUpdateHistoryRepository` +`Add`.
- **Testes** — +3 em `SourceCollectionCommandTests`: auto-histórico (3 entradas `added`/`updated`/`policy_change` com `SourceId` real — prova do fixup), record collection+history manual, todos os erros (404/400). **Total: 140/140 aprovados.**

### Added (Backend — catálogo de fontes write-side: `RegisterDataSource`/`UpdateDataSource`/`SetSourceAccessPolicy`, 2026-12-27)
- **`POST /api/v1/knowledge/sources`**, **`PUT /api/v1/knowledge/sources/{id}`**, **`PUT /api/v1/knowledge/sources/{id}/policy`** — gestão do catálogo de proveniência e das políticas de acesso das fontes. Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `knowledge`.
- **`RegisterDataSourceCommand`** — `kind` ∈ `official|news|social|document|survey` (normalizado), nome obrigatório e **único case-insensitive** → 409; devolve a entidade (Id preenchido no commit, como no MonitorTarget).
- **`UpdateDataSourceCommand`** — PUT dos campos mutáveis (`name`/`kind` null = mantém; `active` controla visibilidade do catálogo); `kind` validado quando fornecido.
- **`SetSourceAccessPolicyCommand`** — **upsert**: uma `SourceAccessPolicy` por fonte (create ou `Update` — nunca duplicada); `policy` ∈ `public|requires_auth|restricted|prohibited` (`prohibited` = coletores não tocam); `ReviewedAt=UtcNow` marca a decisão editorial.
- **Ports/repos** — `IDataSourceRepository` +`FindByIdAsync` (tracked)/`ExistsByNameAsync` (`ToLower`, CI)/`Add`; `ISourceAccessPolicyRepository` +`FindBySourceAsync` (tracked)/`Add`.
- **Testes** — +4 em `SourceCommandTests`: register+update (normalização, dedup CI, inactivação) + política upsert (uma por fonte, `ReviewedAt`), todos os erros (nome duplicado/kind/política inválidos, 404s), 401 anónimo/Viewer, `AuditLog`. **Total: 137/137 aprovados.**

### Added (Backend — ingestão documental write-side: `RegisterDocument`/`AddDocumentVersion`, 2026-12-27)
- **`POST /api/v1/documents`** + **`POST /api/v1/documents/{id}/versions`** — registo de documentos na base de conhecimento. Autorizado: **Admin|Operator**, `IAuditableRequest`, invalida cache `knowledge`.
- **`RegisterDocumentCommand`** — título obrigatório, `documentType` normalizado, `sourceId` validado (404), cria `Document` + `DocumentVersion` **v1 na mesma unidade de trabalho** — documento nunca fica sem versão. A v1 entra via `document.Versions.Add(...)` (fixup de relacionamento EF propaga a FK real no commit — `document.Id` ainda é 0 no handler).
- **`AddDocumentVersionCommand`** — versões **imutáveis** (`version = max+1`); `ContentHash` igual ao da versão mais recente → 409 (conteúdo idêntico não é versão nova); documento inexistente → 404.
- **`IDocumentRepository`** — +`Add(Document)`/`AddVersion(DocumentVersion)`.
- **Fix** — `ReviewValidationCommand` passou a invalidar cache `knowledge` (a fila `/validations` é cacheada — a decisão do revisor ficaria stale sem isto).
- **Testes** — +4 em `RegisterDocumentCommandTests`: register+v1 com FK correcta + v2, erros (título/fonte/documento/hash duplicado), 401 anónimo/Viewer, `AuditLog`. Nota de teste: `IHttpContextAccessor` é `AsyncLocal` — checks anónimo/Viewer têm de ficar em `[Fact]` separado (um `SetUser` no mesmo método contamina os scopes seguintes). **Total: 133/133 aprovados.**

### Added (Backend — comandos write-side de `MonitorTarget`, 2026-12-27)
- **`POST /api/v1/signals/targets`** + **`PUT /api/v1/signals/targets/{id}`** — gestão dos alvos de monitorização (o que cada coletor observa). Autorizado: **Admin|Operator**, `IAuditableRequest` (`AuditResource="MonitorTarget"`), invalida cache `monitor-targets`.
- **`CreateMonitorTargetCommand`** — kind ∈ `page|channel|profile|term|keyword|event|theme` (normalizado lowercase), reference obrigatória, plataforma tem de existir (404), duplicado plataforma+kind+reference → 409. Devolve a **entidade** — o Id identity só existe após o commit do `TransactionBehavior`, mas na mesma instância tracked (licção: comandos create não podem devolver `int` pré-commit).
- **`UpdateMonitorTargetCommand`** — `MonitorTarget.Update(displayName, candidateId, partyId, active)`; **Kind/Reference imutáveis** após criação (mudar a referência partia a continuidade do coletor → cria-se alvo novo); PUT = substituição dos campos mutáveis.
- **`IMonitorTargetRepository`** — +`FindByIdAsync` (tracked), `ExistsAsync` (dedup), `Add`.
- **Testes** — +4 em `MonitorTargetCommandTests` (factory partilhada): create+update com kind normalizado e campos imutáveis preservados, duplicado/kind inválido/referência vazia/plataforma inexistente/alvo inexistente → erros correctos, anónimo/Viewer → 401, `AuditLog` com actor correcto. **Total: 129/129 aprovados.**

### Added (Backend — `ReviewValidationCommand`: decisão do revisor na fila editorial, 2026-12-27)
- **`POST /api/v1/validations/{id}/review`** — primeiro comando write-side do contexto Knowledge: a fila `/api/v1/validations` deixa de ser só leitura. Body `{decision, notes}`; decisão ∈ `approved|rejected|needs_review` (`pending` é estado inicial, não decisão).
- **`ValidationRecord.Review(status, reviewer, notes)`** — método de domínio (antes a entidade não tinha mutação); re-revisão permitida (ex.: `approved`→`needs_review`), cada decisão sobrescreve reviewer/notes/at.
- **`ReviewValidationCommand`** — `BaseCommand<bool>` + `IAuthorizedRequest` (**Admin|Operator**) + `IAuditableRequest` (`AuditResource="ValidationRecord"`); **reviewer vem do `ICurrentUserContext`** (nunca do cliente); 404 se não existir, 400 se decisão inválida, 401 anónimo/Viewer; `AuditBehavior` regista a decisão na trilha imutável atomicamente com a mutação.
- **`IValidationRecordRepository.FindByIdAsync`** — leitura tracked para o handler.
- **Testes** — +4 em `ReviewValidationCommandTests` (factory partilhada, pipeline completo): Admin aprova (status+reviewer+notes+at persistidos), Operator rejeita + `AuditLog` com actor correcto, anónimo/Viewer → `UnauthorizedAccessException` sem mutar, decisão inválida/id inexistente → excepções sem mutar. **Total: 125/125 aprovados.**

### Fixed (Backend — vulnerabilidades NU1902/NU1903 eliminadas, 2026-12-27)
- **Bumps de pacotes** (todos transitivos excepto Identity; versões com >7 dias publicadas):
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.4 → **10.0.16** (NU1902 moderate GHSA-47j5-f64q-w7xc)
  - `Microsoft.EntityFrameworkCore` 10.0.4 → **10.0.16** + `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 → **10.0.4** (alinhamento — NU1605 downgrade)
  - `Swashbuckle.AspNetCore` 10.0.0 → **10.3.1** (resolve `Microsoft.OpenApi` 2.3.0 → NU1903 high GHSA-v5pm-xwqc-g5wc)
  - `Testcontainers.PostgreSql`/`RabbitMq` 4.13.0 → **4.17.0** (resolve `SSH.NET` 2025.1.0 → NU1903 high GHSA-q939-rpr3-3284 + GHSA-mggc-4xg6-vcxf; `Microsoft.Extensions.Identity.Core` 10.0.4 → 10.0.16 via Identity.EFCore)
- `dotnet list package --vulnerable --include-transitive` → **zero pacotes vulneráveis**; suite **121/121** mantida.

### Added (Backend — backtest + calibração automática do modelo preditivo, 2026-12-27)
- **`PredictionBacktester`** (`Infrastructure/Services`) — ports de `apps/ai/backtest.py` + `apps/ai/calibrate.py`, correndo no fim de cada `aei.predict.run` (o §3 não tem fila própria para isto):
  - **Backtest** — para cada eleição com `PredictionRun` E `OfficialResults`, compara a última run com a quota oficial → `BacktestResults` (`mae`/`rmse`/`acc_top2`). **Divergência documentada do script Python**: o oficial é agregado por candidatura via `SUM(Votes)÷total` (quota nacional real) — o join do `backtest.py` comparava `Percentage` provincial com a estimativa nacional (bug).
  - **Calibração** — recupera a componente "atenção" da última run (`att=(final−w·poll)/(1−w)`, sem circularidade) e mede MAE vs sondagem mais recente → `BacktestResults` (`poll_weight_suggestion` clamp [0.4,0.8] + `attention_poll_mae`) — o `predict.py`/consumer já lê a sugestão (<90d) como `w_poll` calibrado, fechando o ciclo.
- **`IPredictRunStore`** — +`GetLatestRunAsync`/`GetLatestRunForElectionAsync` (com `Estimates`), `GetElectionIdsWithRunsAndOfficialResultsAsync`, `GetOfficialSharesAsync` (vazio se não houver votos — nunca estima oficial a partir de percentagens provinciais), `AddBacktest`; `PollAnchor` ganhou `SurveyId` (proveniência nos details).
- **Guardas honestas** — run sem estimativas ou `InputSnapshot` inválido → calibração salta (não envenena `poll_weight`); `w0≥0.999` → skip como no Python.
- **Testes** — +1 em `TaskQueueIntegrationTests` (seed ganhou `Votes` nos `ElectoralResult` — oficial 45/55 nacional): run 2022 semeada com estimativas 50/50 → `mae`/`rmse`=5.0 e `acc_top2`=1.0; calibração escreve `poll_weight_suggestion`∈[0.4,0.8] + `attention_poll_mae`. Fix: `PredictionBacktester` registado na ServiceCollection do teste (consumer falhava ao resolver). **Total: 121/121 aprovados.**

### Added (Backend — `PipelineScheduler` para as task queues batch, 2026-12-27)
- **`PipelineScheduler`** (`IHostedService`, registado em `AddAeiMessaging` — só com broker) — `aei.analytics.aggregate` e `aei.predict.run` não têm producer natural (são janelas temporais): o scheduler verifica a cada 15 min o que está "devido" e enfileira via `IPipelineTasks` (escopo por tick).
- **Config** — `Pipeline:AggregateIntervalHours`/`AggregateWindowHours`/`PredictIntervalHours` (default 24h; janela móvel `[now-24h, now)`), `Pipeline:ElectionYear` (default 2027). Primeira verificação corre no arranque.
- **Testes** — +3 em `PipelineSchedulerTests` (sem broker — `IPipelineTasks` fake + `IServiceScopeFactory` real): primeiro run enfileira os dois; dentro do intervalo não repete; após o intervalo re-enfileira só o que está devido (aggregate 6h vs predict 12h + `ElectionYear` configurável). **Total: 120/120 aprovados.**

### Added (Backend — worker `aei.predict.run` + modelo preditivo v0.4, 2026-12-27)
- **`PredictRunTask`** — contrato `{ElectionYear, TaskId, CorrelationId}` (default 2027); ElectionYear fora de [1900,2100] → DLQ.
- **`IPredictRunStore`** + `PredictRunStore` (`Application|Infrastructure/Predictions`) — dados de entrada do modelo: `PredictionModel` por (name,version), `Election` por ano, mapa de candidaturas, população por província, sinais de atenção (publicações × links `candidate` × sentimento mais recente — preferência `devin-swe2-dev`, paridade predict.py), prior oficial por província, sondagem mais recente, sugestão calibrada de `poll_weight` em `BacktestResults`.
- **`PredictRunConsumer`** (`aei.predict.run`) — **port fiel do `apps/ai/predict.py` v0.4.0** (metodologia ADR 0009 camada 2): atenção `engagement×(1+sentimento)` ponderada por população, prior 2022 onde falta sinal social (viés de cobertura), blend com sondagem (`w_poll=min(0.65, sample/2000×recência 180d)`, calibrável até 0.8 via backtest) → `PredictionRun` + `PredictionEstimate` (sempre com `LowerBound`/`UpperBound`/`UncertaintyNote` — "atenção≠voto") + `PredictionScenario` (1º turno/2º turno/disputado). Append-only; `InputSnapshot` JSON com limitações declaradas; sem dados → run com zero estimates ("dados insuficientes" é resultado válido). Idempotência Inbox por TaskId.
- **`IPipelineTasks.EnqueuePredictionRunAsync`** — `RabbitMqPipelineTasks` + `NullPipelineTasks`; trigger periódico fica para o scheduler futuro (mesma nota do `analytics.aggregate`).
- **Testes** — +3 em `TaskQueueIntegrationTests`: run completa com modelo `aei-attention-v0` v0.4.0 + 2 estimativas ordenadas com intervalos + 3 cenários + snapshot com âncora de sondagem; append-only (2 tasks → 2 runs); ElectionYear inválido → DLQ `aei.dlq.aei.predict.run`. **Total: 117/117 aprovados — as 8 filas do §3 têm workers.**

### Added (Backend — worker `aei.embed.index` + proveniência de embeddings, 2026-12-27)
- **`EmbedIndexTask`** — contrato `{OwnerType, OwnerId, TaskId, CorrelationId}`; OwnerType: `document|publication`.
- **`IEmbedIndexStore`** + `EmbedIndexStore` — resolve o texto do owner (`Document` → título+descrição; `SocialPublication` → texto/descrição), dedup por owner (`HasEmbeddingAsync`), grava `TextEmbedding`.
- **`EmbedIndexConsumer`** (`aei.embed.index`) — `IAiGateway.EmbedAsync` → `TextEmbedding` (vetor JSON + `Model` — proveniência; sem pgvector, coseno em memória, escala MVP). OwnerType inválido → DLQ; owner inexistente/sem texto ou sem provider de embedding → skip honesto. Idempotência Inbox por TaskId.
- **`IAiGateway.EmbedAsync`** passou a devolver `EmbedResult(Vector, Model)` — o modelo que produziu o vetor fica gravado em `TextEmbedding.Model` (reprodutibilidade; antes era hardcoded `"nomic-embed-text"` no ResearchAnswerEngine, que agora usa o modelo real devolvido). Cache de embeddings guarda o `EmbedResult`.
- **`IPipelineTasks.EnqueueEmbedIndexAsync`** — `RabbitMqPipelineTasks` + `NullPipelineTasks`; `PublicationValidateConsumer` faz fan-out para `embed.index` (publication) após as 3 tasks NLP — pipeline §1 completo: ingestão → validação → NLP → embedding.
- **`SerialConsumerDefinition<T>`** — `ConcurrentMessageLimit=1` em todos os consumers de task queue: MassTransit processa mensagens da mesma fila em paralelo por defeito, o que corrompia o dedup check-then-insert (duas `NlpAnalyzeTask` da mesma publicação → duas `ContentAnalysis` — apanhado pelos testes). Serial por fila; filas distintas continuam em paralelo.
- **Testes** — +4 em `TaskQueueIntegrationTests`: publication → `TextEmbedding` único (dedup com 2 tasks) + model do stub; document → embedding; owner inexistente → skip honesto; OwnerType inválido → DLQ `aei.dlq.aei.embed.index`. **Total: 114/114 aprovados.**

### Changed (Frontend — redesign editorial do portal `aei-web`, 2026-12-27)
- **Direcção visual** — "instrumento de observatório" com craft de data journalism, inspirada em referências pesquisadas (SPIEGEL European Elections: takeaway por card; FT Visual Vocabulary: título = mensagem; Colour = Signal: cor cromática só para dado; Center for Civic Design: fluxo geral→específico). Tokens e paleta UniFi dark + dourado mantidos (`VISUAL_DIRECTION.md` §1.1).
- **`index.css`** — camada editorial nova: escala `.aei-display`/`.aei-deck`, kicker com filete dourado, secções numeradas (`.aei-section*`), painel com índice e sheen (`.aei-panel*`), takeaway (`.aei-takeaway`), estatísticas editoriais (`.aei-stat*`), chips, rank rows, selo instrumento (`.aei-seal*`), strip do hero com divisórias, chip Ctrl+K, cartão-ano.
- **Hero** — masthead com display headline, deck, pesquisa com atalho `Ctrl K` visível, strip de stats com divisórias verticais e **selo AEI de instrumento** (anel duplo + pontos cardeais + motto SABER·MEDIR·PREVER) em substituição ao logo circular genérico.
- **KPIs** — cartões substituídos por estatísticas editoriais: marcador de tom (quadrado, cor = sinal), número display tabular, nota e fonte com *dotted leader* — sem ícones circulares genéricos.
- **Painéis (`IntelPanels`/`ShowcaseRows`)** — cada card ganhou **índice (01–09)** e **linha takeaway** com borda dourada (frases derivadas dos dados reais, ex.: "MPLA lidera com 51.2% dos votos nacionais (2022)", "média de 62.3% dos votos"); chips de ano e tabs com `aria-pressed`; listas de ranking com hover; hierarquia de headings corrigida (h1 → h2 de secção → h3 de painel).
- **Home** — 4 secções numeradas (01 Indicadores nacionais · 02 Painéis analíticos · 03 Ciclo eleitoral e forças políticas · 04 Previsões, atualidade e pesquisa) com cabeçalho de filete e meta à direita; copy de estados honestos intacta ("Sem dados carregados", "atenção ≠ intenção de voto").
- **Verificação** — `npm run build` + `oxlint` sem erros; QA Playwright do portal **36/36** (24 rotas §3.1, detalhes, 404 honesto, Ctrl+K, nav, mobile 390 sem overflow, menu); screenshots PNG validados (`/tmp/opencode/portal-shots/`).

### Added (Backend — workers NLP `aei.nlp.{entities,sentiment,topics}`, 2026-12-27)
- **`NlpAnalyzeTask`** — contrato único `{PublicationId, AnalysisType, TaskId, CorrelationId}` com constantes `Entities`/`Sentiment`/`Topics`.
- **`INlpAnalysisStore`** + `NlpAnalysisStore` — leitura da publicação, `HasAnalysisAsync` (dedup por tipo — replay não reprocessa), `HasEntityLinkAsync`, `AddAnalysis`/`AddEntityLink`.
- **`NlpAnalysisConsumer`** (um consumer nos 3 endpoints `aei.nlp.*`) — prompt por tipo → `IAiGateway.CompleteAsync` (mesmo gateway do Research Desk: Ollama/Gemini) → resposta parseada como JSON:
  - **entities** → `ContentAnalysis("entities")` + `PublicationEntityLink` por entidade (`Method="llm"`, `Confidence` do modelo, evidência no resultJson);
  - **sentiment** → `ContentAnalysis("sentiment")` com score validado [-1,1] + label ∈ {positive,negative,neutral,mixed} — fora disso o resultado é marcado `valid=false`, nunca inventado;
  - **topics** → `ContentAnalysis("topics")` com os temas extraídos.
  - `AnalysisType` desconhecido → `ArgumentException` → DLQ. Resposta não-JSON → skip honesto. Idempotência Inbox por TaskId + dedup `HasAnalysisAsync`.
- **`IPipelineTasks.EnqueueNlpAnalysisAsync`** — `RabbitMqPipelineTasks` encaminha para a fila do tipo; `NullPipelineTasks` no-op.
- **Fan-out** — `PublicationValidateConsumer` enfileira as 3 tasks NLP após escrever o `ValidationRecord` (pipeline §1: validar → nlp); em replay dedup da validação as NLP são re-enfileiradas (auto-cura).
- **Testes** — +3 em `TaskQueueIntegrationTests` (stub `IAiGateway` determinístico): entities → análise + 2 `PublicationEntityLink` (dedup por tipo provado com 2 tasks); sentiment+topics → análises com score/confiança; `AnalysisType` inválido → DLQ `aei.dlq.aei.nlp.entities`. **Total: 110/110 aprovados.**
- **Nota** — em produção o `AiGatewayService` precisa de Ollama/Gemini configurado; sem provider o consumer devolve resposta vazia → skip honesto (a publicação fica sem análise até haver IA disponível).

### Added (Backend — worker `aei.analytics.aggregate` + recompute AttentionMetric, 2026-12-27)
- **`AnalyticsAggregateTask`** — contrato `{WindowStart, WindowEnd, CorrelationId}`: a janela é canónica e será apagada+reconstruída (métricas derivadas — recompute idempotente por construção).
- **`IPipelineTasks.EnqueueAttentionAggregationAsync`** — `RabbitMqPipelineTasks` + `NullPipelineTasks`.
- **`IAnalyticsStore`** + `AnalyticsStore` — projecção mínima das publicações na janela (`PublishedAt ?? CollectedAt` em `[start,end)`), links territoriais (só `MentionTerritoryLink` — geografia COM evidência) e de entidades, `ExecuteDeleteAsync` da janela exacta + `AddRange`.
- **`AnalyticsAggregateConsumer`** — recomputa 3 escopos: `national` (sempre, mesmo zero — vazio honesto), `province` (por link territorial) e `entity` (por `PublicationEntityLink`). Engagement = likes+shares+views+comments. **`SentimentScore` fica null** — sentimento estruturado só existe quando os workers `aei.nlp.sentiment` escreverem scores; nunca inventado. Janela inválida (`end <= start`) → `ArgumentException` → DLQ. Idempotência Inbox por TaskId.
- **Wiring** — `AddConsumer<AnalyticsAggregateConsumer>` + endpoint `aei.analytics.aggregate` no pipeline comum (`ConfigureTaskQueue`); `DeadLetterFilter.ExtractMessage` conhece o contrato.
- **Nota** — o trigger periódico (scheduler/cron) fica para uma fatia futura; a porta `IPipelineTasks` já permite enfileirar a janela de qualquer ponto.
- **Testes** — +3 em `TaskQueueIntegrationTests`: recompute nacional+província+entidade com contagens/engagement correctos e `SentimentScore` null; recompute idempotente (sem duplicar); janela inválida → DLQ `aei.dlq.aei.analytics.aggregate`. **Total: 107/107 aprovados.**

### Added (Backend — worker `aei.territory.resolve` + MentionTerritoryLink, 2026-12-27)
- **`TerritoryResolveTask`** — contrato da task `aei.territory.resolve` (TaskId p/ Inbox + CorrelationId).
- **`IPipelineTasks.EnqueueTerritoryResolutionAsync`** — implementada em `RabbitMqPipelineTasks` e `NullPipelineTasks`; `SocialContentCollectedConsumer` faz fan-out paralelo com a validação (auto-cura em replay dedup).
- **`ITerritoryResolutionStore`** + `TerritoryResolutionStore` — carrega a publicação, resolve `ProvinceGuess` contra `GeographicUnit` (nível `province`, code|name case-insensitive), dedup por publicação+província.
- **`TerritoryResolveConsumer`** — **só cria `MentionTerritoryLink` com evidência** (DOMAIN_MODEL §8/§9): match no catálogo → `ProvinceCode` canónico + `Confidence` da publicação + `Evidence="province_guess='…' validado contra o catálogo geográfico"`; sem guess, guess sem correspondência ou link existente → skip honesto. Idempotência Inbox por TaskId + Release em falha.
- **Wiring** — `AddConsumer<TerritoryResolveConsumer>` + receive endpoint `aei.territory.resolve` com o pipeline comum (`ConfigureTaskQueue`: DeadLetterFilter externo + retry configurável); `DeadLetterFilter.ExtractMessage` conhece o novo contrato.
- **Testes** — +2 em `TaskQueueIntegrationTests` (Postgres+RabbitMQ Testcontainers): guess "Luanda" → link com `ProvinceCode=luanda`+confiança+evidência; sem guess / guess "Narnia" → nenhum link. **Total: 104/104 aprovados.**

### Added (Backend — task queues RabbitMQ + DLQ, 2026-12-27)
- **`TaskQueues`** (`Application/Messaging`) — catálogo das 8 filas de tarefa do EVENT_DRIVEN_ARCHITECTURE §3 (`aei.ingest.validate`, `aei.nlp.{entities,sentiment,topics}`, `aei.embed.index`, `aei.territory.resolve`, `aei.analytics.aggregate`, `aei.predict.run`) + `DeadLetterQueue(fila)` → `aei.dlq.<fila>`.
- **Contratos** — `PublicationValidateTask` (TaskId p/ Inbox + CorrelationId fim-a-fim) e `DeadLetterEnvelope` (payload original serializado para replay, erro resumido).
- **`IPipelineTasks`** (porta) — `RabbitMqPipelineTasks` envia para `queue:<fila>` (competing consumers, não pub/sub); `NullPipelineTasks` por defeito quando `Messaging:Enabled` está off.
- **`PublicationValidateConsumer`** (`aei.ingest.validate`, Worker data) — triagem automática da publicação ingerida: campos estruturais ok → `ValidationRecord(entityType="publication", status=approved)`; sem texto/descrição ou `content_type` fora do catálogo → `needs_review`. Alimenta a fila editorial `/api/v1/validations` (Admin|Operator). Idempotência Inbox por TaskId + dedup `HasValidationAsync` (replay não duplica); publicação inexistente → skip honesto.
- **Fan-out** — `SocialContentCollectedConsumer` enfileira a task após persistir; em replay dedup **re-enfileira também** (auto-cura da janela crash-entre-save-e-send). `ISocialIngestionStore.PublicationExistsAsync` → `FindPublicationAsync` (devolve a entidade).
- **`DeadLetterFilter`** (`IFilter<ConsumeContext>`) — middleware mais externo do endpoint (antes do `UseMessageRetry`): só vê a falha após retries esgotados, publica `DeadLetterEnvelope` em `queue:aei.dlq.<fila>` e faz ACK — a fila principal nunca trava (§4). Payload original via `TryGetMessage<T>` dos contratos conhecidos.
- **`DeadLetterQueueBootstrap`** (IHostedService) — declara as 8 filas `aei.dlq.*` duráveis no arranque; sem isto o publish `queue:` do RabbitMQ descarta em silêncio (default exchange não declara filas).
- **Config** — `Messaging:TaskRetryIntervals` (ms, default `1000,5000,15000`) — testes encurtam para o caminho DLQ.
- **Testes** — `TaskQueueIntegrationTests` com Postgres+RabbitMQ Testcontainers e MassTransit real: task válida → `ValidationRecord` + replay sem duplicar; task envenenada (`PublicationId=-1`) → retries → `DeadLetterEnvelope` em `aei.dlq.aei.ingest.validate`. **Total: 102/102 aprovados.**

### Added (Backend — AuditBehavior + IAuditWriter, 2026-12-27)
- **`IAuditWriter`** (porta em `Application/Common/Interfaces`) + **`AuditWriter`** (Infrastructure — `DbContext.Set<AuditLog>().Add`, commita na mesma unidade de trabalho).
- **`AuditBehavior<TRequest,TResponse>`** — port do padrão InfraControl adaptado ao `AuditLog` do AEI: depois do handler ter sucesso escreve uma entrada imutável (actor = utilizador/`anonymous`, action = nome do request, entityType = `AuditResource` do `IAuditableRequest` ou `"ApplicationRequest"`). **Registado depois do TransactionBehavior** → a auditoria commita atomicamente com os dados; queries passam directo; comandos falhados não deixam entrada (a mutação não aconteceu). Apenas metadados — `BeforeJson`/`AfterJson` ficam null (payloads podem conter dados pessoais/segredos; snapshots de domínio ficam a cargo dos handlers).
- **`PublishElectoralResultsCommand`** passa a implementar `IAuditableRequest` (`AuditResource = "ElectoralResult"`).
- **Testes** — +4 em `PipelineBehaviorsIntegrationTests` (entrada com actor+resource, fallback `ApplicationRequest`+actor anónimo, query não auditada, comando falhado sem entrada). Fix: seed de auditoria do `GovernanceIntegrationTests` tornado idempotente por entrada (o `AuditBehavior` já povoa `AuditLogs` via outros testes da fábrica partilhada). **Total: 100/100 aprovados.**

### Added (Backend — Documents/ops write-side read + MonitorTarget, 2026-12-27)
- **Domain/Knowledge** — 6 entidades que completam o pipeline documental legado: `Extraction` (resultado de extração por `DocumentVersion` + `ModelVersion`), `ValidationRecord` (fila de revisão humana claim|extraction|publication|result), `DocumentSource` (vínculo N:N documento↔fonte), `SourceAccessPolicy` (public|requires_auth|restricted|prohibited + TermsNote), `SourceCollection` (auditoria de coletas por fonte), `SourceUpdateHistory` (trilha added|updated|removed|policy_change).
- **Domain/Signals** — `MonitorTarget` (alvos dos coletores: page|channel|profile|term|keyword|event|theme, ligado a plataforma/candidatura/partido, `Active` pausa).
- **Application** — 6 ports novos em `IKnowledgeRepositories` + `IMonitorTargetRepository`; 6 queries cacheáveis + `GetMonitorTargetsQuery` + handlers MediatR → DTOs com fonte/documento resolvidos. **`GetValidationRecordsQuery` é `IAuthorizedRequest` → Admin|Operator** (fila editorial, não leitura pública).
- **Infrastructure** — 7 `IEntityTypeConfiguration` novas (`Extractions`, `ValidationRecords`, `DocumentSources`, `SourceAccessPolicies`, `SourceCollections`, `SourceUpdateHistories`, `MonitorTargets`); DbSets; repositórios; DI.
- **Api** — `KnowledgeController` ganha `/api/v1/{extractions,validations,document-sources,source-policies,source-collections,source-history}`; `SignalsController` ganha `GET /api/v1/signals/targets` (transparência do que é monitorizado).
- **Testes** — +7 (extrações com filtros, document-sources, políticas, coleções, histórico, fila de validação com auth real via factory, monitor targets com filtros). **Total: 96/96 aprovados.**

### Added (Backend — bounded context Timeline (CQRS read, eventos/propostas/marcos), 2026-12-27)
- **Domain/Timeline** — 8 entidades do DOMAIN_MODEL.md §3/§4: `ElectionCycle`, `ElectionRound`, `ElectionTimelineEntry` (marcos oficiais datados com fonte), `PoliticalEvent` + `EventEntityLink` (ligações entidade sem FK polimórfica), `PublicStatement` (discurso/entrevista → Person/Candidacy/DataSource), `Proposal` + `ProposalClaim` (proposta → `SourceClaim` — proveniência obrigatória por afirmação) — tabelas legadas PascalCase, chaves `int`, zero migração.
- **Application/Timeline** — 4 ports (`IElectionCalendarRepository`, `IPoliticalEventRepository`, `IPublicStatementRepository`, `IProposalRepository`); 6 queries `BaseQuery` cacheáveis + handlers MediatR → DTOs com entidades/fontes resolvidas.
- **Infrastructure** — `TimelineConfigurations` (8 `IEntityTypeConfiguration`); 8 DbSets no `AeiDbContext`; `TimelineRepositories` (`AsNoTracking`+`Include`/`ThenInclude`, filtro por `EventEntityLink` via `Any`); DI.
- **Api** — `TimelineController` `/api/v1/{elections/cycles,elections/rounds,elections/timeline,events,statements,proposals}` (leitura pública, envelope `ApiResponse`) — cobre o conteúdo de `/api/catalog/events` do portal.
- **Testes** — `Timeline/TimelineIntegrationTests` (4 testes): ciclos+rondas+marcos ordenados com fonte, eventos com ligações+filtros entidade/território, declarações com pessoa/candidatura/fonte resolvidas, propostas com claims e verificação. **Total: 89/89 aprovados.**

### Added (Backend — bounded context People (CQRS read, núcleo identitário), 2026-12-27)
- **Domain/People** — 9 entidades do DOMAIN_MODEL.md §2: `Person` (≠ Candidacy ≠ cargo; slug para URLs), `BiographySection`, `PoliticalPosition`, `Mandate`, `PartyMembership`, `ElectionCandidacy`, `PartyHistory`, `Coalition`/`CoalitionMember` — tabelas legadas PascalCase, chaves `int`, zero migração.
- **Nota de modelação** — a tabela legada `Candidacies` (Person↔Election↔Party↔Coalition com estado) mapeia para `ElectionCandidacy`: o nome `Candidacy` já está ocupado pela ficha de boletim (tabela `Candidates`). Divergência documentada no próprio entity.
- **Application/People** — portas `IPersonRepository`/`IPartyHistoryRepository`/`ICoalitionRepository`; 4 queries `BaseQuery` cacheáveis (`GetPeopleQuery` com pesquisa ILike por nome/slug, `GetPersonQuery` por id-ou-slug com agregado completo, `GetPartyHistoryQuery`, `GetCoalitionsQuery` com filtro electionId) + handlers MediatR → DTOs.
- **Infrastructure** — `PeopleConfigurations` (9 `IEntityTypeConfiguration`); 9 DbSets no `AeiDbContext`; `PeopleRepositories` (`AsNoTracking` + `Include`/`ThenInclude` do agregado); DI.
- **Api** — `PeopleController` `/api/v1/{people,people/{idOrSlug},parties/{partyId}/history,coalitions}` (leitura pública, envelope `ApiResponse`; pessoa inexistente → 404).
- **Testes** — `People/PeopleIntegrationTests` (5 testes): pesquisa por termo+vazio honesto, perfil por slug com agregado completo (seções/posições/mandatos/vínculos/candidaturas com proveniência), por id+404, história partidária ordenada, coligações com membros+filtro eleição. **Total: 83/83 aprovados.**

### Added (Segurança — anti brute-force no login admin, 2026-12-27)
- **Rate limit por IP em `POST /api/admin/login`** (`AdminAuthEndpoints`) — janela fixa por omissão **5 tentativas/60s** (`Admin:LoginMaxAttempts` / `Admin:LoginWindowSeconds`, configuráveis via env): ao exceder responde **429** com `Retry-After` e mensagem em pt **antes** de verificar credenciais (sem feedback sobre a senha); sucesso limpa a janela do IP; memória limitada (prune de janelas expiradas); estado por app (sem partilha entre hosts de teste). Coberto por 2 testes de integração novos (429 mesmo com senha correcta; reset da janela permite login após expirar) — **suite AdminLogin: 7/7**. Smoke no ar: 5×401 → 429 (`Retry-After: 48`).
- O frontend admin já mostra `body.error` de qualquer status — a mensagem429 aparece no formulário sem alterações.

### Added (Operações — backup e verificação de runtime Docker, 2026-12-27)
- **`scripts/backup.sh`** — backup de código + BD no padrão AGENTS (`/home/bumba/backups/aei_code_*.tar.gz` + `aei_db_*.dump`), com validação (cabeçalho `PGDMP` + `tar -tzf`). Primeira execução: `20261227_193228` (79M código, 313K dump); **restauro provado** em `aei_restore_test` (70 tabelas, `OfficialResults`=98, `SocialPublications`=270) e BD de teste removida.
- **Verificação de runtime Docker** (ressalva da Entrega 1, RUNBOOK §3 actualizado com estado e portos): postgres/kafka/rabbitmq/redis (healthy), Adminer `:8082`, Kafbat UI `:8080`, RedisInsight `:5540`, FastAPI IA `:8000`, Ollama `:11434` (instância do host, modelo `nomic-embed-text`), RabbitMQ via `POST /api/demo/publish`, Kafka produce+consume em `aei.demo.events`, portal `:5173` e admin `:5174`.
- **`docker-compose.yml`** — minio passa ao perfil `storage` (pull exige `docker login` no Docker Hub) e ollama ao perfil `ai` (conflito com o ollama do host em `:11434`); `docker compose up -d` default já não falha neste ambiente (B8 mitigado).

### Fixed (API legada — Kafka inacessível do host, 2026-12-27)
- `Kafka:BootstrapServers` de `localhost:9092` para **`localhost:9093`**: o listener `PLAINTEXT` devolve metadata com `kafka:9092` (nome Docker), pelo que `POST /api/demo/publish` bloqueava ao produzir para o rider Kafka. Com `localhost:9093` (listener `PLAINTEXT_HOST`) o publish RabbitMQ+Kafka completa e o consumidor responde. Em Docker, continuar a usar `Kafka__BootstrapServers=kafka:9092`.

### Added (Backend — bounded context Governance (CQRS read), 2026-12-27)
- **Domain/Governance** — `AuditLog` (trilha imutável: actor/action/entityType + snapshots `BeforeJson`/`AfterJson`), `PublicationStatusRecord` (máquina draft→review→published|archived, cada mudança um registo datado), `Role`/`Permission` (RBAC de domínio legado — o Identity novo continua a ser a autorização efectiva) — DOMAIN_MODEL.md §7, tabelas legadas PascalCase, chaves `int`, zero migração.
- **Application/Governance** — portas `IAuditLogRepository`/`IPublicationStatusRepository`/`IRoleRepository`; 3 queries `BaseQuery` cacheáveis + handlers MediatR → DTOs. `GetAuditLogQuery` implementa `IAuthorizedRequest` → **Admin|Operator** (snapshots operacionais não são leitura pública); publication-status e roles públicos.
- **Infrastructure** — `GovernanceConfigurations` (4 `IEntityTypeConfiguration`); 4 DbSets no `AeiDbContext`; `GovernanceRepositories` (`AsNoTracking`+`Include` Permissions); DI.
- **Api** — `GovernanceController` `/api/v1/governance/{audit,publication-status,roles}` (envelope `ApiResponse`).
- **Testes** — `Governance/GovernanceIntegrationTests` (4 testes, via factory partilhada com pipeline real): anónimo e Viewer→`UnauthorizedAccessException` na auditoria, Admin recebe entradas desc com filtros entity/action, publication-status público com filtros, roles com permissões ordenadas. Seed idempotente (BD partilhada da colecção). **Total: 78/78 aprovados.**
- Nota: `AdminUser` (tabela legada de utilizadores) fica de fora — emails são dados pessoais e a migração para Identity (`AeiUser`) está pendente; expor a lista aguarda essa decisão.

### Added (Backend — bounded context Territorial (CQRS read, geografia histórica), 2026-12-27)
- **Domain/Territorial** — `GeographicUnit` (self-ref `Parent`/`Children`, níveis province|municipality|commune|city|locality), `TerritoryVersion` (vigência `ValidFrom`/`ValidTo` + `GeometryReference` + `IsValidAt`), `TerritorialMapping` (`admin_change|merge|split|rename`) — DOMAIN_MODEL.md §5, mapeados às tabelas legadas PascalCase, chaves `int`, zero migração.
- **Application/Territorial** — portas `IGeographicUnitRepository`/`ITerritoryVersionRepository`/`ITerritorialMappingRepository`; 3 queries `BaseQuery` cacheáveis (`GetGeographicUnitsQuery` com filtros level/parentId, `GetTerritoryVersionsQuery` com `unitId`/`validAt` — geografia da época, `GetTerritorialMappingsQuery` com filtros from/to) + handlers MediatR → DTOs.
- **Infrastructure** — `TerritorialConfigurations` (3 `IEntityTypeConfiguration`); 3 DbSets no `AeiDbContext`; `TerritorialRepositories` (`AsNoTracking`+`Include`); DI.
- **Api** — `TerritorialController` `/api/v1/territory/{units,versions,mappings}` (leitura pública, envelope `ApiResponse`).
- **Testes** — `Territorial/TerritorialIntegrationTests` (5 testes): unidades por nível+pai com ParentName, `validAt` devolve só a vigência da data (geografia da época), versões desc com unidade resolvida, mappings por from/to, nível desconhecido→vazio. **Total: 74/74 aprovados.**
- Nota: as tabelas `GeographicUnits`/`TerritoryVersions`/`TerritorialMappings` existem no schema legado mas ainda sem dados semeados — os endpoints devolvem vazio honesto até à ingestão geográfica.

### Added (Backend — bounded context Knowledge read (documentos/fontes/claims), 2026-12-27)
- **Domain/Knowledge** — nova entidade `DocumentVersion` (versão imutável: `StorageReference` MinIO/URL + `ContentHash`; histórico preservado, DOMAIN_MODEL.md §4) + nav `Document.Versions`; `SourceClaim` ganha `verificationStatus` opcional no construtor.
- **Application/Knowledge** — portas `IDocumentRepository`/`IDataSourceRepository`/`ISourceClaimRepository`; 4 queries `BaseQuery` cacheáveis (`GetDocumentsQuery` com filtros tipo/fonte, `GetDocumentQuery` com versões, `GetDataSourcesQuery` com filtro active, `GetSourceClaimsQuery` com filtros entidade/status) + handlers MediatR → DTOs com fonte resolvida.
- **Infrastructure** — `DocumentVersionConfiguration` (`DocumentVersions`); nav `Versions` em `DocumentConfiguration`; `DocumentVersions` DbSet; `KnowledgeRepositories` (`AsNoTracking`+`Include`); DI.
- **Api** — `KnowledgeController` `/api/v1/{documents,documents/{id},sources,claims}` (leitura pública, envelope `ApiResponse`; documento inexistente → 404 honesto).
- **Testes** — `Knowledge/KnowledgeIntegrationTests` (7 testes): ordenação+fonte+versionsCount, filtros tipo/fonte, detalhe com versões desc, 404, fontes por active, claims com proveniência, filtros entidade/status + vazio honesto. **Total: 69/69 aprovados.**
- Cobre as páginas admin Documentos/Fontes e o catálogo `/api/catalog/documents` do portal passa a ter dados reais atrás de `/api/v1/documents`.

### Added (Backend — bounded context Predictions (CQRS read, Entrega 8 parcial), 2026-12-27)
- **Domain/Predictions** — contexto próprio: `PredictionModel`, `PredictionRun` (nav `Election`), `PredictionEstimate` (ponto + `LowerBound`/`UpperBound` + `UncertaintyNote`), `PredictionScenario`, `PollingSurvey`, `PollingResult`, `BacktestResult` — movidas de `Domain/Research` para `Domain/Predictions` (namespace `AEI.Domain.Predictions`); mapeadas às tabelas legadas PascalCase, chaves `int`, zero migração.
- **Schema** — novas tabelas legadas mapeadas: `PredictionScenarios` (`PredictionScenarioConfiguration`) e `BacktestResults` (`BacktestResultConfiguration`) — passavam a existir no modelo de domínio sem leitura exposta.
- **Application/Predictions** — portas `IPredictionRepository`/`IPollingRepository`; 4 queries `BaseQuery` cacheáveis (`GetLatestPredictionQuery`, `GetPredictionRunsQuery`, `GetPollingSurveysQuery`, `GetBacktestResultsQuery`) + handlers MediatR → DTOs. `LatestPredictionResult` carrega sempre `Disclaimer` ("estimativas com incerteza — não são resultados oficiais nem sondagens") e intervalos de incerteza — atenção ≠ intenção de voto.
- **Infrastructure** — `PredictionRepositories` (`AsNoTracking` + `Include` Election/Model/Candidacy/Party/Results/Estimates/Scenarios); `PredictionScenarioConfiguration` + `BacktestResultConfiguration`; 2 DbSets novos no `AeiDbContext`; DI.
- **Api** — `PredictionsController` `/api/v1/{predictions/latest,predictions/runs,predictions/backtests,polls}` (leitura pública, envelope `ApiResponse`).
- **Testes** — `Predictions/PredictionsIntegrationTests` (4 testes): última previsão com incerteza+disclaimer, histórico de corridas, sondagens com resultados, backtests; vazio honesto sem corridas. **Total: 57/57 aprovados.**
- Nota: o contexto Predictions cobre a fatia de leitura; o pipeline preditivo (treino/execução de modelos, Entrega 8 completa) continua por implementar — hoje serve os dados já produzidos (ex.: corrida #6).

### Added (Frontend — área administrativa `/admin/*` + login HMAC interino, 2026-12-27)
- **App `apps/frontend/aei-admin`** — SPA separada do portal (Vite, porta 5174, `base "/admin/"` + `basename="/admin"` → rotas da spec §3.3 `/admin/{login,eleicoes,resultados,partidos,candidatos,documentos,fontes,geografia,conectores,coleta,processamento,previsoes,modelos,monitoramento,ia,rag,utilizadores,permissoes,auditoria,sistema}`). Layout **copiado verbatim da referência InfraControl** (template Sakai: sidebar+topbar+tabs+footer+bottom-nav+mask, tokens `--uni-*`, tema PrimeReact `lara-light-blue`, CSS `styles.css`/`layout-sakai.css`/`prime-overrides.css`/`mobile.css`/`pages/{login,dashboard}.css`), sem redux (estado local + `localStorage`) e só com o que o AEI usa (sem banners PWA/updates, sem bell/add-menu, sem MFA/Google).
- **Navegação** — `src/nav.ts` com os 19 grupos/rotas da §3.3 agrupadas (Dados/Ingestão/Inteligência · Operação/Acesso/Sistema), rótulos derivados da rota, busca no topbar só sobre o menu; guard `RequireAuth` redireciona para `/admin/login`; 404 honesto.
- **Páginas com dados reais da API legada** — Dashboard (KPIs API/pipeline/ciclos, gráfico de estimativas, frescor, catálogo), Eleições (6 ciclos), Resultados (2022 nacional, estado "sem dados" nos restantes), Partidos/Candidatos (agregados dos resultados oficiais), Geografia (21 províncias), Conectores/Coleta (plataformas + frescor), Processamento/Monitoramento/Sistema (pipeline/freshness/status), Previsões/Modelos (corrida #6 com intervalos e nota "atenção ≠ intenção de voto"), IA (providers), Documentos/Fontes (catálogo honesto), RAG/Utilizadores/Permissões/Auditoria (estados vazios honestos §6.1 — sem endpoints publicados).
- **Login** — `POST /api/admin/login` (`AdminAuthEndpoints.cs` no backend legado): credenciais só de env (`Admin__Email`/`Admin__Password`/`Admin__Secret` — sem defaults fracos, 503 se não configurado), token HMAC-SHA256 stateless 12h, comparação em tempo fixo; `IsAdminToken` pronto para os futuros endpoints administrativos; CORS legado passa a aceitar `http://localhost:5174` via `Frontend__Origins`.
- **QA** — `tsc` 0 erros, `oxlint` 0, build OK; 41/41 verificações E2E Playwright (login ok/erro/sessão persistente/logout/guard, 21 rotas sem 404 indevido, dashboard com KPIs+gráfico, tabelas reais, busca, mobile 390px sem overflow + bottom-nav + drawer, sem erros de console) + 6 screenshots validados (`/tmp/opencode/admin-shots/`).
- **Dashboard (refino)** — painel "Sinais de atenção · 7 dias" ligado a `GET /api/signals/attention` (linhas com entidade/escopo/engajamento e vazio honesto "Sem sinais de atenção na janela"); KPIs clicáveis navegam (API→Monitoramento, Publicações/Análises→Processamento, Ciclos→Eleições).
- **Testes de integração do login** — `AEI.IntegrationTests/AdminAuth/AdminLoginIntegrationTests.cs` (5 testes, host mínimo sem BD/broker, `AdminAuthEndpoints.cs` fonte-ligado no csproj para não colidir com o `Program` da factory): caminho feliz com token válido via `IsAdminToken`, senha errada = mesma resposta de utilizador desconhecido (anti-enumeração, 401 pt), sem credenciais configuradas → 503 honesto, token adulterado/errado rejeitado, corpo vazio → 401 sem vazar secrets. **Suite completa: 62/62 aprovados.**
- **ADR 003** (`docs/adr/decisions/`) — app administrativa separada + login HMAC interino até o Identity novo (`/api/v1/auth`, cookie) servir os dados.

### Added (Backend — adapter MassTransit + primeiro consumer Kafka, 2026-12-27)
- **Pacotes** — `MassTransit`/`MassTransit.RabbitMQ`/`MassTransit.Kafka` 8.3.2 em `AEI.Infrastructure` (mesma versão do legado).
- **Contract** — `AEI.Application/Signals/Contracts/SocialContentCollected`: envelope + payload `SocialContent` com `JsonPropertyName` a espelhar o produtor Python (`aei_collectors/kafka_events.py` — envelope PascalCase, payload snake_case); `EventVersion` semver — consumers ignoram versões desconhecidas.
- **Ports** — `ISocialIngestionStore` (resolve plataforma por código, dedup por `ContentHash`/`(PlatformId, ExternalContentId)`, append-only); `IInboxStore.ReleaseAsync` (liberta claim para retry do broker reprocessar).
- **Infrastructure/Messaging** — `SocialContentCollectedConsumer` (`IConsumer<SocialContentCollectedEnvelope>`, `ProcessAsync` testável sem broker): gate de versão 1.x, Inbox idempotente com release-on-failure, dedup de negócio, skip honesto de plataforma desconhecida/payload inválido → `SocialPublication` persistida. `MassTransitEventBus : IEventBus` via `IPublishEndpoint` com `CorrelationId` em header. `AddAeiMessaging` — RabbitMQ + Kafka rider (`aei.social.raw.v1`, grupo `aei-ingest-group`) **só quando `Messaging:Enabled=true` + connection strings**; caso contrário `LoggingEventBus` transitório mantém-se (testes/dev sem broker).
- **Testes** — `Messaging/SocialIngestConsumerTests` (7 testes): persistência mapeada, dedup por hash, redelivery por eventId via Inbox, plataforma desconhecida, versão 2.0 ignorada sem mark, payload nulo, `ReleaseAsync` reprocessa. **Total: 53/53 aprovados.**
- **Docs** — ADR `docs/adr/decisions/0004-masstransit-adapter-kafka-ingest.md`. Falta: DLQ `aei.dlq.*` e filas RabbitMQ de tarefas com os respetivos consumers.

### Added (Backend — Research Desk migrado para CQRS, 2026-12-27)
- **Domain** — contexto `Research` (sessões anónimas `ResearchSession`/`ResearchQuery`/`ResearchAnswer`/`ResearchCitation` — nunca conta de utilizador; `AiProvider` com cadeia Priority+Enabled+budget; `PredictionModel`/`PredictionRun`/`PredictionEstimate` com incerteza declarada; `PollingSurvey`/`PollingResult`) e contexto `Knowledge` (`DataSource`, `Document` com freshness 90d para tipos aprendidos, `SourceClaim` com proveniência, `TextEmbedding` JSON) — tudo mapeado às tabelas legadas PascalCase, chaves `int`, zero migração (`CandidateId` legado via `HasColumnName`).
- **Application/Research** — porta `IResearchStore` (sessão com tracking, flush intermédio para IDs, histórico de 4 trocas, snapshots para gaps); `IResearchAnswerEngine` + `IAiGateway` + `IWebResearchService`; `AskResearchQuestionCommand` (`BaseCommand`, anónimo — `AnonymousId` só correlaciona conversa; validação 3–500 chars); queries `GetResearchGapsQuery` (perguntas cuja última resposta foi "sem informação") e `SearchWebQuery` (web avulsa, sempre `Verified:false` + disclaimer).
- **Infrastructure** — `ResearchAnswerEngine`: port do pipeline RAG do `ResearchEndpoints` legado — intenção estruturada (SQL: províncias, capital/população, resultados por ano/província, vencedor, previsões, sondagens, atenção) → RAG interno (keyword + embedding semântico coseno sobre `TextEmbeddings`) → síntese LLM com grounding por frase → verificação (official|verified|partial|unverified) → aprendizagem (`qa-learned` Document + embedding). **Opção A mantida**: pesquisa web NÃO entra no fluxo principal. `AiGatewayService`: cadeia dirigida por `AiProviders` (Gemini→Ollama→Pollinations, fallback por defeito), cache 24h respostas / 7d embeddings, budget mensal por provider, `SecretRef` por nome de env. `WebResearchService`: Bing→DDG→Wikipédia pt/en→GDELT, cache 12h, sempre rotulado não verificado. 7 `IEntityTypeConfiguration` (Research) + 4 (Knowledge); 19 DbSets no `AeiDbContext`; DI + `AddHttpClient`.
- **Api** — `ResearchController` `/api/v1/research/{ask,gaps,web}` (`[AllowAnonymous]`, envelope `ApiResponse`).
- **Testes** — `Research/ResearchIntegrationTests` (9 testes): resposta estruturada oficial com citações persistidas, capital de província, persistência sessão/query/resposta/citações, multi-turn na mesma sessão, tópico desconhecido→resposta honesta+gap, documento interno→evidência `aei-rag-v1+internal`, validações, web sempre não verificada. IA/web stubadas (determinístico, zero rede). **Total: 46/46 aprovados.**
- **Fix** — `ResultPublishedDomainEvent.Version`→`ResultVersion` (colidia com `DomainEvent.Version` do schema de evento).

### Added (Backend — ingestão versionada de resultados eleitorais, 2026-12-27)
- **Schema (migração legada `AddElectoralResultVersioning`)** — `OfficialResults` ganha `Version` (provisorio|definitivo|retificado), `VoteCategory` (validos|brancos|nulos|comparecimento), `SupersedesId` + self-FK. Aditiva e nullable — dados existentes intactos. **Requer `dotnet ef database update` na BD `aei` antes de usar a nova API.**
- **Domain/Electoral** — `ElectoralResult` com `Version`/`VoteCategory`/`SupersedesId`/`Supersedes` (nunca UPDATE destrutivo, DOMAIN_MODEL.md §3).
- **Application/Electoral/Commands** — `PublishElectoralResultsCommand` (`BaseCommand<int>` + `IAuthorizedRequest` Admin|Operator): valida versão, lote não-vazio, eleição existente e células duplicadas; resolve supersedes por chave (província, candidatura, ronda, categoria) contra as versões correntes; publica `ResultPublishedDomainEvent` no outbox na mesma transação.
- **Domain/Events** — `ResultPublishedDomainEvent` (electionId, version, rowsPublished).
- **Infrastructure** — `IElectoralResultRepository.GetCurrentResultsAsync` (versões não substituídas) + `Add`; self-FK `Supersedes` na configuração.
- **Api** — `POST /api/v1/electoral/results` (`[Authorize]`, envelope `ApiResponse`).
- **Testes** — `ResultIngestionIntegrationTests` (7 testes): versão+outbox na mesma transação, supersedes sem UPDATE com histórico preservado, VoteCategory não se substitui, versão inválida/lote vazio/duplicados/eleição inexistente→exceções mapeadas, anónimo/Viewer→401. **Total: 37/37 aprovados.**

### Added (Backend — bounded context Signals (CQRS read), 2026-12-27)
- **Domain/Signals** — 7 entidades canónicas do DOMAIN_MODEL.md §9 mapeadas às tabelas legadas (PascalCase, chaves `int`, zero migração): `SocialPlatform`, `SocialPublication` (append-only; `ProvinceGuess`/`TerritoryConfidence` — atribuição territorial COM confiança, nunca localização do autor), `PublicationEntityLink`, `ContentAnalysis` (append-only com `model_version`), `AttentionMetric` (scope national|province|entity; `SentimentScore` é sinal de tom, não intenção de voto), `MentionTerritoryLink` (só com evidência), `CollectionRun` (estado do pipeline de ingestão).
- **Application/Signals** — portas `ISocialPlatformRepository`/`IAttentionMetricRepository`/`ISocialPublicationRepository`/`IPipelineStatusRepository`; queries `BaseQuery` cacheáveis (`GetSocialPlatformsQuery`, `GetAttentionMetricsQuery` com janela/filtros, `GetSocialPublicationsQuery` com `Include` Platform+EntityLinks+Analyses e filtro por entity link, `GetPipelineStatusQuery`) + handlers MediatR → DTOs.
- **Infrastructure** — `SignalsConfigurations` (7 `IEntityTypeConfiguration`, índices `(PlatformId,PublishedAt)`, `(EntityType,EntityReference)`, `(Scope,WindowStart)`); `SignalsRepositories` (`AsNoTracking`, `Include`, filtros opcionais, `Take`); 7 DbSets no `AeiDbContext`; DI.
- **Api** — `SignalsController` `/api/v1/signals/{platforms,attention,publications,pipeline}` (leitura pública, envelope `ApiResponse`): attention aceita `days`/`scope`/`provinceCode`/`entityType`/`entityReference`; publications aceita `platformId`/`entityType`/`entityReference`/`take`.
- **Testes** — `Signals/SignalsIntegrationTests` (7 testes): plataformas ordenadas, métricas por engagement dentro da janela (métrica antiga excluída honestamente), filtro por entidade (vazio), publicações com links+análises, filtro por entity link, plataforma desconhecida→vazio, pipeline status com contagens+corridas. **Total: 30/30 aprovados.**
- Fix: coleções de navegação `IReadOnlyList` com `= []` geravam array de tamanho fixo que o EF não consegue povoar → mudadas para `List<T>`.

### Added (Backend — pipeline CQRS behaviors, 2026-12-22)
- **BuildingBlocks** — `CacheKeyBuilder` (chave `q:{userId}:{roles}:{request}:{paramsHash}` + `tagidx:{tag}`), contratos `ICacheService`/`IDistributedLock` em `BuildingBlocks/Infrastructure`.
- **Application/Common/Behaviors** — 3 behaviors do padrão InfraControl registados por ordem de execução: `AuthorizationBehavior` (IAuthorizedRequest → autenticado sempre; RequiredRoles OR; 401 via UnauthorizedAccessException), `CachingBehavior` (IQuery+ICacheableQuery → cache por tags, chave prefixada `aei:`), `TransactionBehavior` (commands → `IUnitOfWork.SaveChangesAsync` após o handler; queries passam directo).
- **Infrastructure** — `InMemoryCacheService` (singleton, ConcurrentDictionary + índice de tags + TTL + `TryAcquireAsync` atómico; adapter Redis/StackExchange.Redis fica para quando multi-instância justificar — porta não muda); `AddDefaultTokenProviders()` no IdentityCore (bootstrap do admin usa reset-password token).
- **Api** — `HttpCurrentUserContext` (ICurrentUserContext sobre cookie claims) + `AddHttpContextAccessor`.
- **Testes** — `Common/PipelineBehaviorsIntegrationTests` (7 testes): anónimo→401 em comando autorizado, query pública anónima, Admin executa, Viewer rejeitado, autenticado sem roles passa, cache hit (handler corre 1×), commit via UoW sem SaveChanges no handler. **Total: 23/23 aprovados.**
- **Fix infra de testes** — `AeiWebApplicationFactory` passou a fixture de colecção (`[Collection("AeiApi")]`): um único contentor/host para todos os testes de API (elimina race de env vars entre factories paralelas); `AuthenticationIntegrationTests` migrado para a mesma colecção.
- **Fix** — `CachingBehavior` verificava `cached is not null` sem `ExistsAsync`: para value types um miss devolvia `default(T)` não-nulo → falso hit. Corrigido com `ExistsAsync` primeiro.

### Changed (Electoral — alinhamento ao DOMAIN_MODEL canónico, 2026-12-22)
- Renomeadas as entidades do slice Electoral para os nomes canónicos do `docs/data/DOMAIN_MODEL.md` (ADR 0010, fonte de verdade): `Party`→`PoliticalParty`, `Candidate`→`Candidacy`, `OfficialResult`→`ElectoralResult`; porta `IOfficialResultRepository`→`IElectoralResultRepository`; DTO `CandidateName`→`CandidacyName`; ficheiros renomeados em `Domain/Electoral`.
- **Zero impacto em dados**: entidades continuam mapeadas às tabelas legadas (`Parties`, `Candidates`, `OfficialResults` via `ToTable`; `CandidacyId`→coluna `CandidateId` via `HasColumnName`). Schema físico intacto.
- `Candidacy` documenta a separação canónica `Person ≠ Candidacy` (ligação a Person entra com o contexto Knowledge); `ElectoralResult` regista TODO para versionamento provisório/definitivo/retificado + `VoteCategory` + `TerritoryVersion` quando a ingestão versionada chegar.
- Verificação: `dotnet build` 0 erros · **16/16 testes de integração aprovados**.

### Added (Frontend — rotas de detalhe da §3.1, mapa P5 na homepage, busca global e catálogos via API, 2026-12-22)
- **Rotas de detalhe (§3.1):** `/partidos/:slug` (`PartidoDetalhe.tsx` — estatísticas nacionais, tabela provincial 2022, breadcrumb), `/candidatos/:slug` (`CandidatoDetalhe.tsx` — votos nacionais, desempenho por província), `/documentos/:id` e `/acontecimentos/:id` (ficha honesta até ingestão) + `slugify` centralizado em `src/data.ts`; listas de Partidos/Candidatos ligam aos detalhes; 404 honesto para slugs desconhecidos.
- **Mapa P5 entregue na homepage:** componente partilhado `src/components/MapaAngola.tsx` (geoBoundaries AGO ADM1 2021, domínio público, 18 polígonos, cache de fetch, variante `compact`) substitui o placeholder "Mapa em preparação" no painel territorial de `IntelPanels.tsx`; clique numa região navega para `/geografia` com seleção prévia (`location.state.select`); `GEO_TO_API` centralizado em `src/geo.ts`.
- **Busca global (§3.1 "busca global"):** `src/search.ts` (índice de páginas + ciclos estáticos; províncias e partidos/candidatos do CNE 2022 carregados e cacheados) + `src/components/BuscaGlobal.tsx` (botão no cabeçalho, atalho Ctrl/Cmd+K, diálogo `role=combobox/listbox`, navegação ↑↓/Enter/Esc, foco devolvido ao gatilho, estado vazio honesto) — ligado em `Layout.tsx`.
- **Infra → frontend (catálogos públicos):** `apps/backend/AEI.Api/CatalogEndpoints.cs` (`app.MapCatalog()` em `Program.cs`) expõe `GET /api/catalog/indicators` (9 indicadores com `source`·`period`·`status`·`route`), `GET /api/catalog/documents` e `GET /api/catalog/events` (listas vazias = honesto, ≠ 0) com `updatedAt`.
- **Frontend ligado aos catálogos:** hook `src/useCatalog.ts` (matriz §6.1: loading/ok/empty/error+retry); `Indicadores` renderiza os 9 itens da API com linha `fonte · período`; `Documentos`/`Acontecimentos` e os respetivos detalhes passam a estados carregados da API (skeleton → lista/vazio honesto → retry).
- `docs/product/VISUAL_DIRECTION.md` — §2.0 (cabeçalho com busca global + skip-link + nav colapsável), §2 (painel territorial com mapa real), §3 (estados das páginas + nota das extensões `/2027/*` fora da §3.1), §4.1 (P5 entregue), §6.1/§6.2 (implementados), §8 (10 critérios assinalados; rota-fora-da-§3.1 pendente de ratificação), §9 P5 ✅.
- Verificação: `dotnet build` (0 erros) · `npm run build` ✓ · `oxlint` 0 erros/0 avisos · QA programático 27/27 · testes Selenium (busca: província→`/geografia` com painel, ciclo→`/resultados`, Ctrl+K, Esc devolve foco; mapa homepage: 18 polígonos, clique navega; catálogos: 9 indicadores + estados honestos).

### Added (Backend — bounded context Electoral (CQRS read), 2026-12-22)
- **Domain/Electoral** — entidades `Province`, `Election`, `PoliticalParty`, `Candidacy`, `ElectoralResult` com setters privados e factories (chaves `int` — herdam o schema legado PascalCase, zero migração).
- **Application/Electoral** — portas `IProvinceRepository`/`IElectionRepository`/`IElectoralResultRepository`; queries `BaseQuery` cacheáveis (`GetProvincesQuery`, `GetElectionsQuery`, `GetElectionResultsQuery` com `CacheTags`) + handlers MediatR que mapeiam para DTOs (`ProvinceDto`, `ElectionDto`, `ResultRowDto` com joins Candidacy→PoliticalParty e Province).
- **Infrastructure** — `AeiDbContext` com os 5 DbSets; `ElectoralConfigurations` (tabelas PascalCase, `CandidacyId` mapeado à coluna legada `CandidateId`, FKs, índice `(ElectionId, ProvinceId, CandidacyId)`); repositórios com `AsNoTracking` + `Include`/`ThenInclude`.
- **Api** — `ElectoralController` `/api/v1/electoral/{provinces,elections,results?electionId=&provinceId=}` (leitura pública, envelope `ApiResponse`).
- **Testes** — `Electoral/ElectoralIntegrationTests` (5 testes): ordenação por nome/ano, resultados por percentagem com joins, filtro por província, vazio honesto. **Total: 16/16 aprovados.**

### Added (Backend — arquitectura de eventos Outbox/Inbox, 2026-12-22)
- **Domain** — `Entity`/`AggregateRoot` (com `DomainEvents` + `RaiseDomainEvent`), `DomainEvent` base (`EventId` `init` para idempotência no round-trip JSON, `OccurredAt`, `EventType`, `Version`), `IDomainEvent` (MediatR `INotification`), `AppTimeProvider`; entidades `OutboxMessage` (retry, `CorrelationId`) e `ProcessedMessage` (inbox, unicidade EventId+Consumer); primeiro evento real `UserRegisteredDomainEvent` em `AEI.Domain/Events` (convenção de namespace para o dispatcher resolver por nome).
- **Application** — portas `IDomainEventService`, `IOutboxRepository`, `IInboxStore`, `IEventBus`, `ICurrentCorrelation`; `OutboxDispatchHandler<TEvent>` open generic.
- **Infrastructure** — `AeiDbContext` com `OutboxMessages`/`ProcessedMessages`, `SaveChangesAsync` override com `DispatchDomainEventsAsync` (genérico, em `Persistence/MediatorExtension.cs`), `ApplyAuditFields`; configurations snake_case das duas tabelas; `DomainEventService` (serialização `OutboxJson`), `OutboxRepository`, `InboxStore` (idempotência com unique violation), `OutboxDispatcher` (batch + retry + resolução de tipo por convenção), `OutboxDispatcherWorker` (BackgroundService, `Outbox:BatchSize`/`PollIntervalSeconds`), `LoggingEventBus` (transitório até ao adapter MassTransit/RabbitMQ).
- **Api** — `RegisterAsync` publica `UserRegisteredDomainEvent` no outbox após criar o utilizador.
- **Testes** — `Messaging/OutboxPipelineIntegrationTests` (4 testes): evento→outbox na mesma transação, dispatch→bus→`ProcessedAt`, idempotência inbox por (eventId, consumer), falha de broker→retry+pending. **Total: 11/11 aprovados.**
- ADR `docs/adr/decisions/0002-outbox-inbox-events.md`.

### Added (Backend — nova arquitectura Clean Architecture + Identity, 2026-12-22)
- `apps/backend/AEI.sln` — nova solution com `src/AEI.BuildingBlocks`, `src/AEI.Domain`, `src/AEI.Application`, `src/AEI.Infrastructure`, `src/AEI.Api` e `tests/AEI.IntegrationTests`, seguindo o padrão do InfraControl (ADR `docs/adr/decisions/0001-backend-clean-architecture-infracontrol.md`).
- **BuildingBlocks** — `ApiResponse<T>` envelope, `BaseCommand`/`BaseQuery`, `ICommand`/`IQuery`, `IAuthorizedRequest`, `ICurrentUserContext`, `ICacheableQuery`, `IDomainEvent`, `IRepository`/`IUnitOfWork`.
- **Identity (ASP.NET Core Identity, chaves Guid)** — `AeiUser : IdentityUser<Guid>` com `DisplayName`; `AeiDbContext : IdentityDbContext<AeiUser, IdentityRole<Guid>, Guid>`; roles `Admin`/`Operator`/`Viewer` (`AEI.Application/Common/AeiRoles.cs`).
- **Application/Identity** — `IIdentityAuthenticationService` (register/login), `BootstrapAdminOptions` + `IAdminBootstrapper` (admin inicial via `AEI:Admin:*`, idempotente).
- **Infrastructure** — `IdentityAuthenticationService` (UserManager/RoleManager, erros pt-BR), `AdminBootstrapper`, `AddInfrastructure()` (Npgsql + IdentityCore + roles).
- **Api** — `Program.cs` (cookie auth `IdentityConstants.ApplicationScheme`, CORS credenciado, Swagger), `GlobalExceptionHandler` (ArgumentException→400, KeyNotFound→404, UnauthorizedAccess→401, InvalidOperation→409), `AuthenticationController` (`/api/v1/auth`: register, login, logout, me) com envelope `ApiResponse`.
- **Testes de integração** (`tests/AEI.IntegrationTests`) — `AeiWebApplicationFactory` (PostgreSQL real via Testcontainers `postgres:17-alpine` + WebApplicationFactory) e `AuthenticationIntegrationTests`: 7 testes cobrindo register→login→me com cookie, senha errada e e-mail inexistente (mesmo 401 anti-enumeração), me sem auth (401), email duplicado (409), logout revoga cookie, bootstrap do admin por configuração. **7/7 aprovados**.
- Nota: testes requerem Docker e `TESTCONTAINERS_RYUK_DISABLED=true` (Docker Hub exige auth para o ryuk neste ambiente).
- O `apps/backend/AEI.Api` legado continua a correr em paralelo; schema/dados preservados.

### Changed (Frontend — P4 rota "Redes sociais" resolvida, 2026-12-20)
- `apps/frontend/aei-web/src/pages/Sinais.tsx` — kicker e título passam a "Ciclo 2027 · redes sociais" / **"Redes sociais · sinais de atenção"** (coerência com o rótulo do nav; rota oficial mantida em `/2027/sinais`, sem rotas fora de `FUNCTIONAL_SPECIFICATION.md` §3.1).
- `docs/product/VISUAL_DIRECTION.md` — §9 P4 ✅, §2.0 linha do nav atualizada.

### Added (Frontend — P3 tipografia: Inter Variable auto-hospedada, 2026-12-20)
- `apps/frontend/aei-web/package.json` — `@fontsource-variable/inter@5.3.2` (ficheiros locais, zero pedidos a domínios externos).
- `src/main.tsx` — import de `@fontsource-variable/inter` (eixo variável 100–900).
- `src/index.css` — `--font-family: 'Inter Variable', 'Inter', system-ui, ...` (antes Inter declarada mas nunca carregada; caía em `system-ui`).
- `docs/product/VISUAL_DIRECTION.md` — §1.4 marcada como aprovada, §9 P3 ✅.
- Verificação: `npm run build` OK · `oxlint` OK · `document.fonts.check('16px "Inter Variable"')` → `true`.

### Added (Frontend — homepage reconstruída secção a secção (Fases A–C), 2026-12-20)
- `src/components/Layout.tsx` — navegação pública de **9 itens** com ícones PrimeIcons, **toggle claro/escuro** (localStorage `aei-theme`; `?theme=` respeitado no estado inicial), rodapé com linha de 10 links, texto institucional, data e **indicador ao vivo** do `/api/status`.
- `src/pages/Home.tsx` + `src/components/home/` — homepage completa com dados reais da API: `Hero.tsx` (pesquisa client-side províncias/anos/páginas + selo AEI), `Kpis.tsx` (4 cartões com ícone circular colorido — azul/violeta/verde/laranja — nota curta e linha `Fonte · data`), `IntelPanels.tsx` (grelha **5/4/3**: histórico com barras + rótulos de valor + chips de anos, território com ranking de vencedor por província, redes com tabs/métricas/gráfico), `ShowcaseRows.tsx` (eleições por ano, partidos e candidatos, análises, previsões com donut centrado no modelo, notícias com estado vazio honesto, AI Research Desk).
- `src/data.ts` — helpers `nationalRows` (só 2022 tem rows na API) e `provinceWinners` (ranking % do candidato vencedor por província — `Votes:null` nas linhas provinciais; usado `Percentage`).
- `src/index.css` — tokens `--aei-violet` / `--aei-orange` (só decoração de ícones KPI, nunca séries de dados).
- `src/theme.ts` — `cssVar()` para o chart.js resolver `var(--aei-*)` + `page` com `flex: 1 0 auto` (footer colado ao fundo do viewport).
- `docs/product/VISUAL_DIRECTION.md` — §2.0 (nav de 9 itens + toggle + rodapé com indicador de estado), §2 (blocos atualizados para a estrutura entregue), §1.3 (tokens violeta/laranja), §9 (P5 detalhado).
- Correções: espaçamento `gap` removido dos `.grid` PrimeFlex (empurrava colunas para nova linha); canvas dos gráficos com `height: 100%` (o chart.js criava canvas de 300px e descentrava o donut); `Layout` ignorava `?theme=`.
- Verificação: `npm run build` OK · `oxlint` sem erros novos · screenshots Firefox headless (dark, `?theme=light`, 900px, 600px) confirmam grelha, tema claro e responsividade.

### Added (Frontend — estilo UniFi dark + stack PrimeReact, 2026-12-20)
- `apps/frontend/aei-web/package.json` — dependências de UI: `primereact@10.9.9`, `primeflex@4`, `primeicons@8`, `chart.js@4` (v11 do PrimeReact é "unstyled" e foi descartado; usado o v10 com temas).
- `src/main.tsx` — imports globais: PrimeFlex CSS, tema PrimeReact `lara-dark-blue`, PrimeIcons.
- `src/index.css` — variáveis do tema PrimeReact sobrescritas para o estilo **UniFi dark** (fundo `#07090d`, superfícies `#0d1017`, acento dourado `#e8b93e`, Inter) — decisão P7 do utilizador (substitui o híbrido claro/escuro anterior).
- `src/theme.ts` — tokens `C`/`L` remapeados para a paleta UniFi; `panelDark`/`cardL`/`pageLight` passam a superfícies escuras.
- `src/components/Layout.tsx` — cabeçalho/rodapé UniFi com navegação PrimeIcons (`pi pi-home`, `pi pi-calendar`, `pi pi-map`, `pi pi-globe`, `pi pi-chart-bar`, `pi pi-book`) e classes PrimeFlex.
- `src/pages/Home.tsx` — componentes PrimeReact: `Card`, `Chip`, `Button`, `Tag`, `Skeleton` (estados de carregamento) e **`Chart` (chart.js)** para o Bloco 5; grid PrimeFlex nos blocos 1/4/6; ícones de plataforma (`pi-facebook`, `pi-youtube`, `pi-twitter`, `pi-hashtag`); Tags de estado por plataforma e `Tag warning` de dados fictícios.
- `src/pages/Historia.tsx` / `Resultados.tsx` — seletor de ano convertido para `Button` do PrimeReact.
- `docs/product/VISUAL_DIRECTION.md` — §1.1 (estilo UniFi), §1.3 (paleta aprovada), §1.5 (superfícies), §1.7 (stack), §9 (P7 registado).
- Verificação: `npm run build` OK · `oxlint` sem erros · screenshots headless confirmam render escuro com série do gráfico presente.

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
