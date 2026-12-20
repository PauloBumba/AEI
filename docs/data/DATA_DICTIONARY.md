# AEI — Dicionário de Dados (conceitual)

> Derivado de `docs/data/DOMAIN_MODEL.md` (ADR 0010). Define entidades, atributos-chave e regras — o DDL físico será gerado desta base.
> Convenção: `id` surrogate key; `created_at`/`updated_at` em todas; soft-delete via `archived_at` quando aplicável.

## Pessoas e política

| Entidade | Atributos-chave | Regras |
|---|---|---|
| `Person` | id, full_name, public_name, birth_date?, birth_place?, slug | Pessoa pública; dados biográficos exigem fonte |
| `BiographySection` | person_id, section, content, source_claim_id, verification_status | Cada secção tem fonte própria |
| `PoliticalParty` | id, name, acronym, founded_date?, ideology_text?, slug | Ideologia = o que o partido declara + fontes |
| `PartyMembership` | person_id, party_id, valid_from, valid_to? | Vínculo temporal |
| `Coalition` | id, name, election_id | Coligação é por eleição |
| `CoalitionMember` | coalition_id, party_id | — |
| `Mandate` | person_id, office, body, valid_from, valid_to? | Cargo público com período |
| `PoliticalPosition` | person_id, statement, position_date, source_claim_id | Posição datada e fontada |

## Eleitoral

| Entidade | Atributos-chave | Regras |
|---|---|---|
| `ElectionCycle` | id, name ("2027"), phase | Agrupa eleições do ciclo |
| `Election` | id, cycle_id, type, scheduled_date?, official_source | Tipo: presidencial, autárquica... |
| `ElectionRound` | election_id, round_number, date? | 1ª/2ª volta |
| `Candidate` | id, person_id, ballot_name | Candidato = Person + contexto eleitoral |
| `Candidacy` | person_id, election_id, party_id?, coalition_id?, status, status_date, source_claim_id | Estados: anunciado→pré→apresentada→admitida→eleito/não_eleito |
| `ElectionProposal` | id, election_id, party_id?, title, document_id, comparison_tags | Programa/proposta documental |
| `PublicStatement` | id, person_id, statement_type, occurred_at, text_ref, source_id | Discurso, entrevista, debate |
| `ElectoralResult` | election_id, territory_version_id, party_id?, candidate_id?, vote_category, votes, pct?, unit, version, supersedes_id? | version: provisorio/definitivo/retificado; null≠0≠unknown |
| `VoteCategory` | code (validos/brancos/nulos/comparecimento), label | Categoria fixa |
| `ElectionTimelineEntry` | cycle_id, entry_date, title, description, source_id | Marcos oficiais |

## Território e geografia

| Entidade | Atributos-chave | Regras |
|---|---|---|
| `GeographicUnit` | id, type (country/province/municipality/commune/city/locality), name, parent_id?, code | Identificadores estáveis |
| `TerritoryVersion` | geographic_unit_id, valid_from, valid_to?, geometry (PostGIS), source_id | Vigência da divisão |
| `TerritorialMapping` | from_version_id, to_version_id, mapping_type, note | Correspondência entre versões |

## Conteúdo, fontes e pesquisa

| Entidade | Atributos-chave | Regras |
|---|---|---|
| `Source` | id, name, institution, type, url?, coverage, access_conditions, update_frequency, validation_status | Toda fonte catalogada |
| `SourceAccessPolicy` | source_id, terms, allowed_uses, restrictions | Condições de uso |
| `SourceCollection` | source_id, collected_at, collector, record_count | Registo de recolhas |
| `SourceUpdateHistory` | source_id, changed_at, change_desc | Histórico |
| `SourceClaim` | id, source_id, entity_type, entity_id, claim_text, claim_date, published_at?, collected_at, verification_status, verified_by?, territory_id? | Afirmação atribuída; território só com evidência |
| `Document` | id, title, doc_type, category_id?, published_at? | Documento do arquivo |
| `DocumentVersion` | document_id, version, file_ref (MinIO), checksum | Versões imutáveis |
| `DocumentExtraction` | document_version_id, extracted_text_ref, extractor, model_version? | Saída de IA/OCR |
| `DocumentValidation` | extraction_id, status, reviewer_id, notes | Revisão humana |
| `DocumentSource` | document_id, source_id | Liga documento↔fonte |
| `PoliticalEvent` | id, title, event_date, category, description | Acontecimento datado |
| `EventEntityLink` | event_id, entity_type, entity_id, role | Liga acontecimento↔entidades |
| `ResearchSession` | id, anonymous_token, created_at, ip_hash? | Sessão anónima |
| `ResearchQuery` | session_id, query_text, asked_at | Pergunta |
| `ResearchAnswer` | query_id, answer_text, model_version, generated_at | Resposta versionada |
| `ResearchCitation` | answer_id, target_type, target_id | FK obrigatória — só registos existentes |
| `AnonymousUsageRecord` | session_token_hash, endpoint, used_at | Rate limiting/métricas — não é conta |

## Governança

| Entidade | Atributos-chave | Regras |
|---|---|---|
| `AdminUser` | id, email, invite_token?, status | Sem registo público |
| `Role` / `Permission` | code, description / role_id, permission_code | Permissões configuráveis |
| `AuditLog` | actor_id, action, entity_type, entity_id, before?, after?, at | Imutável |
| `PublicationStatus` | entity_type, entity_id, status, changed_by, changed_at | rascunho→revisão→publicado |
| `ValidationRecord` | entity_type, entity_id, validator_id, status, notes, at | Validação humana |

## Convenções de estados

- `verification_status`: `unverified → pending_review → verified → disputed → rejected` (+`archived`)
- `publication_status`: `draft → in_review → published` (+`rejected`, `archived`)
- `candidacy.status`: `announced → pre_candidate → filed → admitted → elected | not_elected`
- `electoral_result.version`: `provisional → final` (+`rectified` com `supersedes`)
