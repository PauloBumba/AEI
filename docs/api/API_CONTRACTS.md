# AEI — Contratos Conceituais de API

> Contratos **conceituais** (não é OpenAPI). Derivados de `FUNCTIONAL_SPECIFICATION.md` v1.3 + `ELECTION_2027_SPEC.md` + `DOMAIN_MODEL.md`.
> **Estado de implementação** (Entrega 2): endpoints marcados ✅ já existem na API; os restantes são planeados por entrega.

## 1. Convenções

- **Dois grupos de endpoints:** `/api/public/*` (sem auth) e `/api/admin/*` (JWT obrigatório).
- Listas: paginação (`?page=&size=`), filtros por query params.
- Erros: `{ "error": { "code": "...", "message": "..." } }`.
- Todo recurso público devolve `source`/`verification_status` quando factual.
- IDs: UUID ou slug estável para entidades públicas (partidos, candidatos, eleições).

## 1.1 Endpoints já implementados (Entrega 2)

| Método | Endpoint | Estado |
|---|---|---|
| GET | `/health` | ✅ |
| GET | `/api/status` | ✅ |
| GET | `/api/provinces` | ✅ |
| GET | `/api/elections` | ✅ |
| GET | `/api/elections/{year}/results` | ✅ |
| GET | `/api/social-platforms` | ✅ |
| POST | `/api/demo/publish` | ✅ (demo MassTransit) |

## 2. API pública — recursos

### Portal e navegação

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/public/home` | Agregados da home (eleições, indicadores, documentos recentes) |
| GET | `/api/public/search?q=` | Busca global (entidades, documentos, acontecimentos) |

### História e eleições

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/public/history` | Linha do tempo da história política |
| GET | `/api/public/elections` | Lista de eleições (filtros: year, type, cycle) |
| GET | `/api/public/elections/{id}` | Detalhe da eleição (contexto, participantes, resultados) |
| GET | `/api/public/elections/{id}/results` | Resultados por território/partido/candidato |
| GET | `/api/public/elections/{id}/timeline` | Marcos oficiais da eleição |

### Ciclo 2027

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/public/cycle/2027` | Estado do ciclo: fase atual, marcos, cobertura |
| GET | `/api/public/cycle/2027/candidacies` | Candidaturas por estado (filtros: status, party, province) |
| GET | `/api/public/cycle/2027/statements` | Declarações públicas do ciclo |
| GET | `/api/public/cycle/2027/events` | Acontecimentos do ciclo |
| GET | `/api/public/cycle/2027/proposals` | Programas/propostas documentados |

### Pessoas, partidos, território

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/public/parties`, `/api/public/parties/{slug}` | Partidos |
| GET | `/api/public/people`, `/api/public/people/{slug}` | Pessoas/biografias |
| GET | `/api/public/candidates/{slug}` | Perfil de candidato (biografia+trajetória+propostas+declarações) |
| GET | `/api/public/territories` | Hierarquia geográfica (por período de eleição) |
| GET | `/api/public/territories/{id}/panel?election=` | Painel territorial |
| GET | `/api/public/territories/{id}/results?election=` | Resultados do território |

### Documentos, fontes, pesquisa

| Método | Endpoint | Descrição |
|---|---|---|
| GET | `/api/public/documents`, `/api/public/documents/{id}` | Biblioteca documental |
| GET | `/api/public/events`, `/api/public/events/{id}` | Acontecimentos |
| GET | `/api/public/sources` | Fontes e metodologia |
| GET | `/api/public/indicators` | Indicadores documentados |
| GET | `/api/public/polls` | Pesquisas com metodologia |
| GET | `/api/public/signals` | Sinais públicos agregados (atenção por plataforma/região/entidade) — Entrega 7 |
| GET | `/api/public/signals/{entity}/series` | Série temporal de atenção — Entrega 7 |
| GET | `/api/public/predictions` | Estimativas/cenários com incerteza + track record — Entrega 8 |
| GET | `/api/public/predictions/backtests` | Resultados de backtesting do modelo — Entrega 8 |
| POST | `/api/public/research/query` | Research Desk (rate limited, anónimo) |
| GET | `/api/public/research/{session}/answers/{id}` | Resposta com citações |

## 3. API administrativa (`/api/admin/*`)

Autenticação JWT + policies por papel. Grupos:

- `/api/admin/auth` — login, refresh, convites
- `/api/admin/elections`, `/api/admin/results` — gestão eleitoral + importação
- `/api/admin/parties`, `/api/admin/people`, `/api/admin/candidacies`
- `/api/admin/documents`, `/api/admin/sources`, `/api/admin/claims`
- `/api/admin/territories` — gestão geográfica e versões
- `/api/admin/review` — fila de validação (claims, extractions, contents)
- `/api/admin/publication` — transições de estado (draft→review→published)
- `/api/admin/users`, `/api/admin/roles`, `/api/admin/audit`
- `/api/admin/system` — health, filas, métricas (operador técnico)
- `/api/admin/monitoring` — catálogo de fontes/páginas/termos monitorizados (Entrega 7)
- `/api/admin/collectors` — estado dos coletores, execuções, falhas, reprocessamento (Entrega 7)
- `/api/admin/predictions` — modelos, runs, estimativas, backtests (Entrega 8)

Toda mutação admin gera `AuditLog`. Toda publicação passa por `PublicationStatus`.

## 4. Contratos com serviços internos

| Consumidor | Produtor | Contrato |
|---|---|---|
| Backend .NET | Serviço IA (Python/FastAPI) | `POST /ai/query` (pergunta → resposta+citações), `POST /ai/embed`, `POST /ai/extract` |
| Frontend | Backend .NET | REST JSON acima |
| Workers | RabbitMQ/MassTransit | Mensagens tipadas por tarefa |
| Coletores → Kafka | MassTransit Kafka | `aei.social.*.v1`, `aei.dados_brutos`, `aei.eventos` (ver `EVENT_DRIVEN_ARCHITECTURE.md`) |
| Ingestão eleitoral | PostgreSQL direto | Importação idempotente por chave natural (`ELECTORAL_DATA_INGESTION.md`) |

## 5. Regras de contrato

1. Endpoints públicos **nunca** expõem dados não publicados (`publication_status=published` apenas).
2. Recursos factuais incluem `source` e `verification_status`.
3. `null` ≠ `0` ≠ `unknown` — resultados e campos opcionais distinguem ausência de zero.
4. Datas sempre ISO-8601; percentagens sempre com `unit`.
5. Research Desk: resposta inclui `citations[]` com `target_type`+`target_id` resolúveis.
