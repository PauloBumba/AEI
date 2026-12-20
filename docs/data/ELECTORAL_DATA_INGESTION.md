# AEI — Ingestão de Dados Eleitorais (Entrega 2)

> Escopo: histórico eleitoral de Angola + proveniência de fontes oficiais + infraestrutura Kafka. **Não inclui** conectores de redes sociais (Entrega 7) nem modelos preditivos (Entrega 8).
> Regra de honestidade: nada entra sem fonte identificável; lacunas de cobertura são declaradas, nunca preenchidas por inferência.

## 1. O que é ingestão de dados eleitorais

Dados **estruturados e oficiais**: resultados por província/município, calendário, registo eleitoral, candidaturas, partidos/coligações, mandatos. Diferente de notícias e publicações sociais, estes dados têm **fonte única ou pequena** (CNE, Diário da República, parlamento) e exigem **rastreabilidade ao nível do registo**.

## 2. Fontes priorizadas (ver `SOURCE_CATALOG.md`)

| Prioridade | Fonte | Conteúdo | Estado de acesso |
|---|---|---|---|
| P0 | CNE — cne.ao | Resultados oficiais, calendário, registo | 🟡 formato/API **a confirmar** (B5) |
| P0 | Diário da República | Proclamações de resultados, leis | 🟡 digital público |
| P1 | Assembleia Nacional | Mandatos, deputados | 🟡 portal público |
| P1 | INE | Demografia/território (contexto) | 🟡 publicações |
| P2 | Partidos (sites oficiais) | Programas, candidaturas | A catalogar |

## 3. Modos de ingestão

| Modo | Quando | Ferramenta |
|---|---|---|
| **Importação estruturada** | Resultados em formato tabular/CSV/API | Script ETL → PostgreSQL |
| **Extração documental** | Resultados só em PDF/proclamação | Pipeline documental → revisão humana |
| **Registo manual admin** | Fontes sem formato digital | Painel admin (Entrega 6) com `SourceClaim` obrigatório |
| **Notificação de evento** | Qualquer modo | Evento Kafka para invalidar caches e alertar |

**Kafka não é obrigatório para a carga inicial** — resultados históricos são dados estruturados de baixa frequência. Kafka entra para: (a) eventos de "novo resultado publicado/atualizado", (b) invalidação de cache, (c) auditoria de ingestão. O caminho principal é importação transacional direta no PostgreSQL.

## 4. Eventos Kafka de dados eleitorais

Tópicos existentes reutilizados (`EVENT_DRIVEN_ARCHITECTURE.md`):

| Evento | Tópico | Quando |
|---|---|---|
| `OfficialResult.Published.v1` | `aei.eventos` | Novo resultado oficial registado |
| `Election.CalendarUpdated.v1` | `aei.eventos` | Calendário/registo atualizado |
| `DataSource.Validated.v1` | `aei.dados_brutos` | Fonte oficial verificada |

Payload mínimo: `EventId`, `EventType`, `EventVersion`, `OccurredAt`, `CorrelationId`, `SourceReference` (URL/documento oficial), `ElectionId`, escopo territorial.

## 5. Requisitos de proveniência (obrigatório)

Cada `OfficialResult` e cada registo histórico deve ter:

- `SourceReference` — URL, documento ou referência arquivística da fonte oficial.
- `PublishedAt` — data de publicação oficial (não a data de recolha).
- `verification_status` — `confirmed | disputed | unverified`.
- `SourceClaim` quando o dado sustenta uma afirmação pública no portal.
- Para dados em disputa (ex.: 1992): posições documentadas de cada fonte, sem "resolver" a disputa (`ELECTION_HISTORY.md` §3).

## 6. Chaves de deduplicação e idempotência

| Entidade | Chave natural | Regra |
|---|---|---|
| `OfficialResult` | `(ElectionId, ProvinceId, CandidateId, Round)` | Reimportação atualiza, nunca duplica |
| `Candidate` | `(FullName, PartyId, ElectionId)` | Fuzzy match exige revisão admin |
| `Election` | `(Year, Type)` | Único |
| `Province` | `Code` (DIVIMA) | Único; histórico de divisão antes/depois da Lei 14/24 |

Reprocessamento seguro: importações são idempotentes por chave natural; eventos Kafka têm `EventId` + `CorrelationId`.

## 7. Cobertura territorial e temporal

- **Divisão administrativa**: usar a vigente **na data do dado** — antes de 01/01/2025 registos pertencem às 18 províncias anteriores (Cuando-Cubango incluída); depois, às 21 da Lei 14/24. `GEOGRAPHY_STRATEGY.md`.
- **Granularidade**: nacional → província → município (se a fonte disponibilizar). Lacunas municipais declaradas.
- **Estados de cobertura** por eleição seguem `ELECTION_HISTORY.md` §1 — atualizar à medida que fontes são validadas.

## 8. Limitações conhecidas (honestas)

1. **B5**: formato de disponibilização dos resultados históricos pela CNE por confirmar — pode limitar granularidade municipal.
2. Resultados de 1992 são historicamente contestados — o AEI apresenta fontes, não um veredito.
3. Dados pré-2008 podem existir apenas em papel/digitalizações — pipeline documental com revisão humana.
4. Nenhuma inferência para preencher lacunas — ausência de dado é reportada como ausência.

## 9. Critérios de conclusão da Entrega 2

- [ ] Modelo de dados implementado (domínio .NET — 19 entidades) — código escrito, build a verificar.
- [ ] Seed: 21 províncias (Lei 14/24), eleições 1992–2027, plataformas — implementado.
- [ ] Endpoints de leitura de dados eleitorais — implementados.
- [ ] Tópicos/eventos de dados eleitorais definidos — documentado neste ficheiro + contratos.
- [ ] **Pendente**: resultados oficiais 1992–2022 carregados com `SourceReference` (bloqueado por B5).
- [ ] **Pendente**: verificação de runtime (Docker) — B8.
