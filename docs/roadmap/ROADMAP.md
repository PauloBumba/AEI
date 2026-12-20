# Roadmap do AEI

> Estado de cada fase deve ser confirmado em `PROJECT_STATUS.md` e `docs/project-progress/`. Nada conta como feito sem evidência de execução/teste.
> **Fonte de verdade do plano:** `docs/product/MVP_SCOPE.md` — 9 entregas verificáveis.
> Última revisão: 2026-12-19 (alinhado com a visão preditiva v1.3).

## As 9 entregas do MVP

### Entrega 1 — Fundação técnica ✅ (com ressalvas)
- [x] Monorepo: `apps/backend` (.NET 10), `apps/frontend` (React+TS), `apps/ai` (Python+FastAPI), `building-blocks/contracts`, `infrastructure`, `docs`, `docker-compose.yml`
- [x] Docker Compose: PostgreSQL+PostGIS+pgvector, Kafka, RabbitMQ, Redis, MinIO, Ollama
- [x] Backend: health checks, Swagger, EF Core, MassTransit (RabbitMQ `aei.demo.tasks` + Kafka `aei.demo.events`), `POST /api/demo/publish`
- [x] Frontend: página de status ligada à API
- [x] FastAPI: health + endpoint demonstrativo + 11 testes
- [x] Contratos de eventos versionados (envelope + exemplos)
- [ ] **Pendente**: verificação de runtime Docker (pull de imagens falhou — B8); autenticação admin ainda não implementada (prevista na Entrega 6)

### Entrega 2 — Dados eleitorais 🔄 (em curso)
- [x] Modelo de domínio: ~62 tabelas previstas (`TABLE_INVENTORY.md`), 19 implementadas
- [x] Seed: 21 províncias (Lei 14/24), eleições 1992–2027, 4 plataformas sociais
- [x] Endpoints públicos: `/api/provinces`, `/api/elections`, `/api/elections/{year}/results`, `/api/social-platforms`
- [x] Especificação de ingestão: `ELECTORAL_DATA_INGESTION.md` (fontes, proveniência, dedup, Kafka)
- [ ] **Pendente**: resultados oficiais 1992–2022 com `SourceReference` — bloqueado por **B5** (fonte CNE por confirmar)
- [ ] **Pendente**: migrations EF Core + PostgreSQL físico (quando schema estabilizar)

### Entrega 3 — Portal público ⬜
- [ ] Rotas públicas: `/`, `/2027`, `/historia`, `/eleicoes`, `/resultados`, `/partidos`, `/candidatos`, `/geografia`, `/research`, `/2027/sinais`, `/2027/previsoes`
- [ ] Busca global, estados vazios honestos, responsivo
- [ ] Ligação às APIs públicas da Entrega 2

### Entrega 4 — Dashboards ⬜
- [ ] Indicadores documentados (definição, fórmula, fonte)
- [ ] Tabelas, gráficos, comparações históricas, mapas territoriais
- [ ] Separação visual: resultado oficial ≠ pesquisa ≠ sinal ≠ previsão

### Entrega 5 — Research Desk ⬜
- [ ] RAG: embeddings + pgvector + Ollama/LLM
- [ ] Consultas com citações verificáveis (só registos existentes)
- [ ] Rate limit, sessão anónima, tratamento de ausência de evidências

### Entrega 6 — Administração ⬜
- [ ] ASP.NET Core Identity + convites + RBAC
- [ ] Gestão de eleições, resultados, partidos, candidatos, documentos, fontes
- [ ] Publicação controlada (rascunho→revisão→publicado), AuditLog
- [ ] Gestão do catálogo de monitorização e coletores

### Entrega 7 — Coleta e sinais 🔄 (estrutura adiantada)
- [x] 4 coletores estruturados (Facebook, YouTube, X, TikTok) — config, auth, rate-limit, retry, paginação, logs, dedup, métricas
- [x] Modelo `SocialContent` + normalizadores por plataforma
- [x] Catálogo administrável de fontes/termos
- [x] Eventos Kafka `aei.social.{raw,validated,rejected,metrics.updated,collection.failed}.v1`
- [x] Scheduler fora da API HTTP
- [x] 8 testes (11 total passando)
- [ ] **Pendente**: credenciais/aprovações das plataformas (**B6** — crítico: social é fonte primária)
- [ ] **Pendente**: consumer Kafka → PostgreSQL (workers da arquitetura)
- [ ] **Pendente**: classificação IA (entidades/sentimento/temas) sobre publicações
- [ ] TikTok: acesso Research API muito restrito — pode ser inviável sem parceria

### Entrega 8 — Previsões ⬜
- [ ] Índice de atenção digital v1 (sobre dados reais coletados)
- [ ] Modelo estatístico calibrado (resultados 1992–2022 + pesquisas)
- [ ] Backtesting com métricas públicas (`BacktestResult`)
- [ ] Estimativas com intervalos de incerteza + cenários + track record
- [ ] Página `/2027/previsoes` com disclaimers
- [ ] **Regra**: atenção ≠ intenção de voto; dados insuficientes → dito honestamente

### Entrega 9 — Homologação ⬜
- [ ] Testes integrados, segurança, desempenho
- [ ] Backup + teste de restauro efetivo (`RUNBOOK.md`)
- [ ] Observabilidade mínima (OTel/Prometheus/Grafana)
- [ ] Publicação

## Pós-MVP

- Kubernetes/cluster multi-máquina (ADR 0008 — só com gatilhos de justificação)
- Detetor de bots/astroturfing (fase posterior, risco declarado no ADR 0009)
- Modelo estatístico completo (Camada 3 do ADR 0009) com dados suficientes
- Pesquisas próprias com amostragem (se decidido)
- Área pessoal / cadastro público (se decidido retomar)

## Bloqueios

| Bloqueio | Afeta | Estado |
|---|---|---|
| B1 pacote/repo incompleto | contexto | aberto |
| B5 fonte oficial de resultados (CNE) | Entrega 2 | aberto — crítico |
| B6 aprovações de API (Meta, X, YouTube, TikTok) | Entrega 7 | aberto — crítico |
| B7 consentimento/privacidade | Entrega 5+ | aberto |
| B8 verificação de runtime Docker | Entrega 1/9 | aberto — ambiente |
| B9 sede de Cubango por confirmar | dados | aberto — verificação |
