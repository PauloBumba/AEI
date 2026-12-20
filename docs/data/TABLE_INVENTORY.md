# AEI — Inventário Completo de Tabelas e Relacionamentos

> Lista **todas** as tabelas previstas no modelo de domínio oficial (`DOMAIN_MODEL.md`, ADR 0010 + secção 9 v1.3) e como se relacionam.
> Legenda: ✅ implementada no código · 🔗 tabela de ligação gerada por N:M.
> **Estado 2026-12-20:** as ~62 tabelas de domínio estão criadas via EF Core migrations (`InitialCreate` + `CompleteDomainModel`) — verificado com inserts de teste em todas.
> Convenção: `A → B` = A tem chave estrangeira para B (A pertence a B). `A ↔ B` = relação N:M.

## Resumo

| Domínio | Tabelas | Estado |
|---|---|---|
| Identidade e política | 9 | 📋 |
| Eleitoral | 8 | 🔄 parcial (Election, OfficialResult) |
| Fontes e proveniência | 14 | 📋 |
| Geografia | 3 | 🔄 parcial (Province) |
| Sinais públicos | 8 | 🔄 parcial (SocialPlatform, SocialPublication, links, CollectionRun) |
| Preditivo | 6 | 🔄 parcial (todas as 6 escritas, não migradas) |
| Pesquisa e IA | 5 | 📋 |
| Governança | 6 | 📋 |
| Infra/mensageria | ~3 | 📋 (outbox, inbox) |
| **Total previsto** | **~62** | **62 implementadas** (migration `CompleteDomainModel`) |

---

## 1. Identidade e política

| # | Tabela | Descrição | Relaciona-se com |
|---|---|---|---|
| 1 | `Person` ✅ | Pessoa pública (candidato, líder, figura histórica) | → tem muitas `BiographySection`, `Candidacy`, `Mandate`, `PoliticalPosition`, `PartyMembership`, `PublicStatement` |
| 2 | `BiographySection` ✅ | Secção biográfica com fonte+verificação | → `Person`, → `SourceClaim` |
| 3 | `Candidacy` ✅ | Participação de Person numa Election, com máquina de estados | → `Person`, → `Election`, → `PoliticalParty?`, → `Coalition?` |
| 4 | `Mandate` ✅ | Cargo público exercido (órgão + período) | → `Person` |
| 5 | `PoliticalPosition` ✅ | Posição/declaração atribuída e datada | → `Person` |
| 6 | `PartyMembership` ✅ | Vínculo temporal pessoa↔partido | → `Person`, → `PoliticalParty` |
| 7 | `PoliticalParty` 📋 | Partido político | → tem `PartyMembership`, `Candidacy`, `ElectionProposal`, `PartyHistory`; ↔ `Coalition` via `CoalitionMember` |
| 8 | `Coalition` 📋 | Coligação eleitoral | → tem `CoalitionMember`, `Candidacy` |
| 9 | `CoalitionMember` 🔗 | Partido dentro de coligação | → `Coalition`, → `PoliticalParty` |
| 10 | `PartyHistory` ✅ | Trajetória do partido (fusões, splinters) | → `PoliticalParty` |

## 2. Eleitoral

| # | Tabela | Descrição | Relaciona-se com |
|---|---|---|---|
| 11 | `ElectionCycle` ✅ | Ciclo eleitoral (ex.: "2027") | → tem muitas `Election` |
| 12 | `Election` 🔄 | Eleição (presidenciais, autárquicas, gerais) | → `ElectionCycle?`; tem `ElectionRound`, `Candidacy`, `ElectoralResult`, `ElectionTimelineEntry`, `ElectionProposal` |
| 13 | `ElectionRound` ✅ | 1ª volta, 2ª volta, fase | → `Election` |
| 14 | `ElectoralResult` 🔄 | Resultado oficial por território/entidade/categoria | → `Election`, → `TerritoryVersion` (vigente na data!), → `PoliticalParty?`, → `Candidate?`, → `VoteCategory`; auto-relação `supersedes` (versionamento) |
| 15 | `ElectionTimelineEntry` ✅ | Marcos oficiais datados | → `Election` |
| 16 | `ElectionProposal` 📋 | Programa/proposta eleitoral | → `Election`, → `PoliticalParty`, → `Document` |
| 17 | `ProposalClaim` ✅ | Proposta → fonte que a sustenta | → `ElectionProposal`, → `SourceClaim` |
| 18 | `VoteCategory` 🔄 | Categoria de voto (válidos, brancos, nulos, comparecimento) | enum/tabela de referência — hoje é campo em `OfficialResult` |

## 3. Fontes e proveniência

| # | Tabela | Descrição | Relaciona-se com |
|---|---|---|---|
| 19 | `Source` 📋 | Origem (CNE, partido, órgão, media, arquivo) | tem `SourceAccessPolicy`, `SourceCollection`, `SourceUpdateHistory`, `SourceClaim`, `DocumentSource` |
| 20 | `SourceAccessPolicy` ✅ | Condições de acesso da fonte | → `Source` |
| 21 | `SourceCollection` ✅ | Registo de cada recolha | → `Source` |
| 22 | `SourceUpdateHistory` ✅ | Histórico de atualizações da fonte | → `Source` |
| 23 | `SourceClaim` 📋 | Afirmação atribuída a fonte sobre entidade | → `Source`, → `TerritoryVersion?` (só com evidência), → `ENTITY_REF` polimórfico (Person/Party/Election/Event...) |
| 24 | `Document` 📋 | Documento original (PDF, ata, programa) | tem `DocumentVersion`, `DocumentSource` |
| 25 | `DocumentVersion` 📋 | Versão imutável do documento | → `Document`, tem `DocumentExtraction` |
| 26 | `DocumentExtraction` 📋 | Texto/conteúdo extraído | → `DocumentVersion`, tem `DocumentValidation` |
| 27 | `DocumentValidation` 📋 | Validação da extração | → `DocumentExtraction` |
| 28 | `DocumentSource` 🔗 | Liga Document↔Source | → `Document`, → `Source` |
| 29 | `PoliticalEvent` ✅ | Acontecimento datado | tem `EventEntityLink` |
| 30 | `EventEntityLink` 🔗 | Evento ↔ entidades envolvidas | → `PoliticalEvent`, → `ENTITY_REF` |
| 31 | `PublicStatement` ✅ | Declaração pública (discurso, entrevista) | → `Source`, → `ENTITY_REF` |
| 32 | `ENTITY_REF` 🔄 | Referência polimórfica (tipo+id) | usada por `SourceClaim`, `EventEntityLink`, `PublicationEntityLink`, `ResearchCitation`, `PredictionEstimate`, `PollingSurvey` — **decisão pendente**: tabela única vs. FKs separadas (ver ADR 0010) |

## 4. Geografia

| # | Tabela | Descrição | Relaciona-se com |
|---|---|---|---|
| 33 | `GeographicUnit` 🔄 | Unidade territorial (província→localidade) | auto-relação `parent` (hierarquia); tem `TerritoryVersion` |
| 34 | `TerritoryVersion` 📋 | Versão vigente do território (geom PostGIS + datas) | → `GeographicUnit`; mapeada-para outras versões via `TerritorialMapping`; referenciada por `ElectoralResult`, `SourceClaim`, `AttentionMetric`, `MentionTerritoryLink`, `PredictionEstimate` |
| 35 | `TerritorialMapping` 🔗 | Correspondência entre versões territoriais | → `TerritoryVersion` (origem), → `TerritoryVersion` (destino) |

> **Implementado hoje:** `Province` (21 províncias, Lei 14/24) — será substituída/estendida por `GeographicUnit`+`TerritoryVersion` quando a geografia histórica entrar (Entrega 3+).

## 5. Sinais públicos (redes sociais)

| # | Tabela | Descrição | Relaciona-se com | Estado |
|---|---|---|---|---|
| 36 | `SocialPlatform` | Plataforma (FB, TikTok, YouTube, X...) | tem `SocialPublication`, `MonitorTarget`, `CollectionRun` | ✅ |
| 37 | `MonitorTarget` | Fonte monitorizada (página, canal, termo, tema) | → `SocialPlatform`, → `Candidate?`, → `Party?` | ✅ |
| 38 | `SocialPublication` | Publicação coletada (texto, url, métricas, hash) | → `SocialPlatform`, → `MonitorTarget?`; tem `PublicationEntityLink`, `ContentAnalysis`; índice único `(PlatformId, ExternalContentId)` + `ContentHash` (dedup) | ✅ |
| 39 | `PublicationEntityLink` | Publicação ↔ entidade mencionada (classificação IA) | → `SocialPublication`, → `ENTITY_REF` | ✅ |
| 40 | `ContentAnalysis` | Análise IA (sentimento, temas, score, model_version) | → `SocialPublication` | ✅ |
| 41 | `AttentionMetric` | Agregado de atenção (entidade×território×janela×plataforma) | → `ENTITY_REF?`, → `TerritoryVersion?` (só com evidência) | ✅ |
| 42 | `MentionTerritoryLink` | Localização evidenciada de menção | → `ENTITY_REF?`, → `TerritoryVersion` | 📋 |
| 43 | `CollectionRun` | Execução de coleta (sucesso/falha/itens/correlação) | → `SocialPlatform`, → `MonitorTarget?` | ✅ |

## 6. Preditivo

| # | Tabela | Descrição | Relaciona-se com | Estado |
|---|---|---|---|---|
| 44 | `PredictionModel` | Versão do modelo (método, parâmetros, treino) | tem `PredictionRun`, `BacktestResult` | ✅ |
| 45 | `PredictionRun` | Execução datada de previsão | → `PredictionModel`, → `Election?`; tem `PredictionEstimate`, `PredictionScenario` | ✅ |
| 46 | `PredictionEstimate` | Estimativa (valor + limites + incerteza) | → `PredictionRun`, → `ENTITY_REF?`, → `TerritoryVersion?` | ✅ |
| 47 | `PredictionScenario` | Cenário (base/otimista/pessimista + premissas) | → `PredictionRun` | ✅ |
| 48 | `BacktestResult` | Estimativa vs. resultado oficial (MAE/RMSE...) | → `PredictionModel`, → `Election?`/`ElectoralResult` | ✅ |
| 49 | `PollingSurvey` | Pesquisa pública (âncora de calibração) | → `ENTITY_REF?`; amostra, metodologia, fonte | ✅ |

## 7. Pesquisa e IA (Research Desk)

| # | Tabela | Descrição | Relaciona-se com |
|---|---|---|---|
| 50 | `ResearchSession` 📋 | Sessão anónima de pesquisa | tem `ResearchQuery` |
| 51 | `ResearchQuery` 📋 | Pergunta feita | → `ResearchSession`, tem `ResearchAnswer` |
| 52 | `ResearchAnswer` 📋 | Resposta gerada (model_version) | → `ResearchQuery`, tem `ResearchCitation` |
| 53 | `ResearchCitation` 📋 | Citação → registo real | → `ResearchAnswer`, → `ENTITY_REF` (só registos existentes — IA nunca inventa) |
| 54 | `AnonymousUsageRecord` ✅ | Rate limit/métricas de uso anónimo | → `ResearchSession` — **não é conta de usuário** |

## 8. Governança

| # | Tabela | Descrição | Relaciona-se com |
|---|---|---|---|
| 55 | `AdminUser` 📋 | Utilizador admin (convite) | → `Role`; tem `AuditLog` |
| 56 | `Role` ✅ | Papel (admin geral, operador, revisor...) | tem `Permission` |
| 57 | `Permission` ✅ | Permissão granular | → `Role` |
| 58 | `AuditLog` 📋 | Trilha imutável (quem, o quê, quando, antes/depois) | → `AdminUser`, → `ENTITY_REF` |
| 59 | `PublicationStatus` ✅ | Estado de publicação (draft→review→published) | → `ENTITY_REF` (state machine) |
| 60 | `ValidationRecord` 📋 | Registo de validação de conteúdo | → `ENTITY_REF`, → `AdminUser` |

## 9. Infraestrutura / mensageria

| # | Tabela | Descrição | Relação |
|---|---|---|---|
| 61 | `OutboxMessage` 📋 | Transactional Outbox (PostgreSQL) | escrita na mesma transação do negócio → relay publica no broker |
| 62 | `InboxMessage` 📋 | Inbox/dedup de consumo | `MessageId` único → idempotência |

---

## Como ler os relacionamentos — exemplo real

```
Election (2022)
   └──< ElectoralResult ──> TerritoryVersion (Luanda, vigente em 2022)
   └──< ElectoralResult ──> Candidate ──> Person ──< PartyMembership ──> PoliticalParty
   └──< Candidacy ──> Person
```

Uma consulta de "resultado de X em Luanda 2022" percorre: `ElectoralResult → Election + TerritoryVersion + Candidate → Person → PartyMembership → PoliticalParty`.

## Decisões pendentes sobre o modelo

1. **`ENTITY_REF` polimórfico** vs. FKs tipadas por entidade — afeta 6 tabelas; decidir antes do DDL físico (recomendação: FKs tipadas para integridade, `ENTITY_REF` só onde polimorfismo é real).
2. **`Province` ↔ `GeographicUnit`** — fundir ou manter província como vista da unidade territorial.
3. **Comentários de publicações** — hoje dentro de `SocialPublication`; se o volume justificar, viram `SocialComment` própria (Entrega 7).
4. **Partidos históricos** — `PartyHistory` cobre fusões; verificar se basta para 1992 (partidos extintos).

## Ligação com o código

- Implementado: `apps/backend/AEI.Api/Domain/Entities.cs` (19 classes = tabelas 12,14,36–41,43,44–49 simplificadas).
- Mapeamento conceitual→físico diverge em nomes (`Election`→`Election`, `OfficialResult`→`ElectoralResult`, `Candidate`→`Candidacy`+`Person` fundidos por agora) — **simplificação temporária da Entrega 2**; o modelo completo entra nas entregas seguintes.
- DDL físico: EF Core Migrations quando o schema estabilizar (não antes — modelo ainda evolui).

---

## Mapeamento para EF Core (implementação)

Todas as tabelas são geridas por **EF Core** no `apps/backend/AEI.Api` — sem SQL manual. Convenções adotadas:

### Propriedades de navegação + FK explícita

```csharp
public class OfficialResult
{
    public Election Election { get; set; } = null!;   // navegação
    public int ElectionId { get; set; }               // FK → coluna física
}
```

- Relação **N:1** → propriedade de navegação de referência + `<Entidade>Id`.
- Relação **1:N** → `List<T>` no lado principal (ou só FK no lado dependente).
- **Opcional** → FK `int?` + navegação nullable (`PartyId?`).

### Configuração fluente (`OnModelCreating`)

```csharp
modelBuilder.Entity<SocialPublication>()
    .HasIndex(p => new { p.PlatformId, p.ExternalContentId })
    .IsUnique();                    // dedup físico

modelBuilder.Entity<SocialPublication>()
    .HasIndex(p => p.ContentHash);
```

Regras já aplicadas:
- Índice único `(PlatformId, ExternalContentId)` — deduplicação de publicações.
- Índice em `ContentHash`, `PublishedAt`, `(ElectionId, ProvinceId, CandidateId)` para resultados, `(PlatformId, StartedAt)` para CollectionRun.
- Enums (`Platform`, `Status`) → `string` no banco via conversão (legível em queries).

### Convenções EF por defeito (aproveitadas)

- PK `Id` → `serial`/`identity` no PostgreSQL.
- Timestamps `CreatedAt`/`CollectedAt` → `timestamptz`.
- Strings longas (`TextContent`, `ResultJson`) → `text`.
- `decimal` para percentagens/estimativas → `numeric` (precisão, nunca float para dinheiro/votos).

### Migrações

- `dotnet ef migrations add <Nome>` quando o schema estabilizar — **não antes**: o modelo ainda evolui entre entregas.
- Seed via `HasData` ou `SeedData.SeedAsync` no arranque (dev).
- NUNCA editar migration aplicada — sempre nova migration.

### O que EF NÃO resolve (decisões manuais)

- `ENTITY_REF` polimórfico → EF não gera FK polimórfica; vai ser resolvido com FKs tipadas ou tabela de ligação (pendente).
- PostGIS (`geometry`) → configuração manual de coluna via `NetTopologySuite` quando `TerritoryVersion` entrar.
- pgvector (`vector`) → extensão customizada ou SQL raw nas migrations.
- Outbox/Inbox → tabelas normais EF + lógica de relay.
