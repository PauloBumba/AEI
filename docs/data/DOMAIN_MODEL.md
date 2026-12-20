# AEI — Modelo de Domínio Oficial (conceitual)

> **Fonte de verdade do modelo de dados.** Consolida e substitui os modelos anteriores em `DOMAIN_AND_DATA.md` (ver ADR 0010).
> Base funcional: `docs/product/FUNCTIONAL_SPECIFICATION.md` v1.2 §8 + `docs/product/ELECTION_2027_SPEC.md` §4.
> Estado: **aprovado como modelo conceitual** — o DDL físico será derivado deste documento.

## 1. Princípios do modelo

1. **Pessoa ≠ Candidato ≠ Candidatura ≠ Cargo** — quatro conceitos distintos.
2. **Temporalidade explícita** — entidades políticas mudam ao longo do tempo; quase tudo tem vigência.
3. **Proveniência obrigatória** — toda afirmação liga-se a `Source`/`SourceClaim`.
4. **Estado de verificação** — nada é "facto" sem passar pelo fluxo de validação.
5. **Geografia histórica** — território tem versões; resultados ligam-se à versão vigente na data.
6. **Separação de evidências** — resultado oficial, pesquisa, menção pública e análise de IA são tipos de claim distintos.

## 2. Núcleo identitário

```
Person (pessoa pública: candidato, líder, figura histórica)
   │ 1:N
   ├──< Candidacy (participação numa Election com estado)
   ├──< Mandate (cargo público exercido, com período)
   ├──< PoliticalPosition (posição/declaração atribuída, datada)
   └──< BiographySection (secção biográfica com fonte+verificação)

PoliticalParty ──< PartyMembership (vínculo temporal pessoa↔partido)
PoliticalParty ──< CoalitionMember >── Coalition (coligação eleitoral)
```

- Uma `Person` pode ter várias `Candidacy` em eleições diferentes, por partidos diferentes, em períodos diferentes.
- `Candidacy.status`: `anunciado_partido → pre_candidato → candidatura_apresentada → candidatura_admitida → eleito | nao_eleito` — cada transição é um evento datado com fonte.
- `Mandate`: cargo + órgão + início/fim; uma pessoa acumula mandatos ao longo da vida.

## 3. Eleitoral

```
ElectionCycle (ex.: "2027") ──< Election (presidenciais, autárquicas...)
Election ──< ElectionRound (1ª volta, 2ª volta, fase)
Election ──< Candidacy >── Candidate/Person
Election ──< ElectoralResult >── Party|Candidate (por VoteCategory)
Election ──< ElectionTimelineEntry (marcos oficiais datados)
ElectionProposal ──< ProposalClaim (proposta → fonte)
```

- `ElectoralResult` liga `Election` + `TerritoryVersion` + `Party|Candidate` + `VoteCategory` (válidos, brancos, nulos, comparecimento) + `unit` + `version` (provisório/definitivo/retificado).
- **Versionamento de resultados**: nunca UPDATE destrutivo — nova `version` com `supersedes`.

## 4. Conteúdo e fontes

```
Source (origem: CNE, partido, órgão oficial, media, arquivo)
   ├──< SourceAccessPolicy (condições de acesso)
   ├──< SourceCollection (recolhas/registos)
   └──< SourceUpdateHistory

Document ──< DocumentVersion ──< DocumentExtraction ──< DocumentValidation
DocumentSource (liga Document↔Source)

SourceClaim (afirmação atribuída a uma fonte, sobre uma entidade)
   ├── entity_type + entity_id (Person, Party, Election, Event...)
   ├── claim_text, claim_date, published_at, collected_at
   ├── verification_status, verified_by
   └── territory_id? (só com evidência — ver GEOGRAPHY_STRATEGY)

PoliticalEvent (acontecimento datado) ──< EventEntityLink (pessoas/partidos/eleições envolvidos)
PublicStatement (declaração pública: discurso, entrevista, debate) → Source + entity
ElectionProposal (programa/proposta) → Document + Source
```

## 5. Geografia (resumo — detalhe em `GEOGRAPHY_STRATEGY.md`)

```
GeographicUnit (tipo: província|município|comuna|cidade|localidade)
   └──< TerritoryVersion (vigência: valid_from, valid_to, geometry PostGIS)
TerritoryVersion ──< TerritorialMapping (correspondência entre versões — ex.: município que mudou de província)
ElectoralResult.territory_version_id → TerritoryVersion vigente na data da eleição
```

## 6. Pesquisa e IA

```
ResearchSession (anónima) ──< ResearchQuery ──< ResearchAnswer ──< ResearchCitation
ResearchCitation → Document|SourceClaim|ElectoralResult (o que sustentou a resposta)
AnonymousUsageRecord (rate limiting / métricas — NÃO é conta de usuário)
```

Regra: resposta de IA só pode citar `SourceClaim`/`Document`/`ElectoralResult` existentes — nunca "conhecimento" sem registo.

## 7. Governança

```
AdminUser ──< Role ──< Permission
AuditLog (toda ação admin: quem, o quê, quando, antes/depois)
PublicationStatus + ValidationRecord (fluxo rascunho→revisão→publicado)
```

## 8. Regras de integridade (resumo)

| Regra | Implementação |
|---|---|
| Toda afirmação tem fonte | `SourceClaim.source_id` NOT NULL; `Document` exige `DocumentSource` |
| Nada publicado sem validação | `PublicationStatus` state machine; `validation_status` em claims/results |
| Histórico preservado | updates criam nova versão/record; `AuditLog` imutável |
| Zero ≠ ausência ≠ desconhecido | `ElectoralResult` distingue `null` (sem dados), `0` (zero votos), `unknown` |
| Geografia da época | `ElectoralResult` referencia `TerritoryVersion`, não `GeographicUnit` atual |
| IA não inventa | `ResearchCitation` FK obrigatória para registos existentes |
| Menção sem local ≠ local inventado | `SourceClaim.territory_id` nullable; null = "localização desconhecida" |

## 9. Entidades avaliadas e descartadas/adiadas

- `Prediction`/`Aggregate`/`Signal` de redes sociais — **adiados pós-MVP** (modelo antigo substituído).
- `PublicMention`/`MentionTerritoryLink` — mantidos como `SourceClaim` + `territory_id` + tipo `mention` (não é preciso modelo paralelo).
- `SavedResearch`/`UserCollection` — **fora do MVP** (sem contas públicas).
