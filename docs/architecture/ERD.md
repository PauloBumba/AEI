# AEI — Diagrama Entidade-Relacionamento (DER)

> Derivado de `docs/data/DOMAIN_MODEL.md` (ADR 0010) e `DATA_DICTIONARY.md`. Conceitual — o DDL físico será gerado desta base.
> Fonte canónica do diagrama: [`docs/diagrams/erd.mmd`](../diagrams/erd.mmd).

## 1. DER principal (mermaid)

```mermaid
erDiagram
    %% ============ IDENTIDADE E POLÍTICA ============
    PERSON ||--o{ BIOGRAPHY_SECTION : "tem"
    PERSON ||--o{ CANDIDACY : "candidata-se"
    PERSON ||--o{ MANDATE : "exerce"
    PERSON ||--o{ POLITICAL_POSITION : "declara"
    PERSON ||--o{ PARTY_MEMBERSHIP : "vincula-se"
    PERSON ||--o{ PUBLIC_STATEMENT : "profere"

    POLITICAL_PARTY ||--o{ PARTY_MEMBERSHIP : "tem membros"
    POLITICAL_PARTY ||--o{ CANDIDACY : "apresenta"
    POLITICAL_PARTY ||--o{ ELECTION_PROPOSAL : "propõe"
    POLITICAL_PARTY ||--o{ PARTY_HISTORY : "trajetória"

    COALITION ||--o{ COALITION_MEMBER : "inclui"
    COALITION_MEMBER }o--|| POLITICAL_PARTY : "partido"
    COALITION ||--o{ CANDIDACY : "candidatura"

    %% ============ ELEITORAL ============
    ELECTION_CYCLE ||--o{ ELECTION : "contém"
    ELECTION ||--o{ ELECTION_ROUND : "rodadas"
    ELECTION ||--o{ CANDIDACY : "recebe"
    ELECTION ||--o{ ELECTORAL_RESULT : "produz"
    ELECTION ||--o{ ELECTION_TIMELINE_ENTRY : "marcos"
    ELECTION ||--o{ ELECTION_PROPOSAL : "programas"

    CANDIDACY }o--|| PERSON : "pessoa"
    CANDIDACY }o--|| ELECTION : "eleição"
    CANDIDACY }o--o| POLITICAL_PARTY : "partido"
    CANDIDACY }o--o| COALITION : "coligação"

    ELECTORAL_RESULT }o--|| ELECTION : "eleição"
    ELECTORAL_RESULT }o--|| TERRITORY_VERSION : "território-vigente"
    ELECTORAL_RESULT }o--o| POLITICAL_PARTY : "partido"
    ELECTORAL_RESULT }o--o| CANDIDATE : "candidato"
    ELECTORAL_RESULT }o--|| VOTE_CATEGORY : "categoria"
    ELECTORAL_RESULT ||--o| ELECTORAL_RESULT : "supersedes"

    %% ============ GEOGRAFIA ============
    GEOGRAPHIC_UNIT ||--o{ GEOGRAPHIC_UNIT : "parent"
    GEOGRAPHIC_UNIT ||--o{ TERRITORY_VERSION : "versões"
    TERRITORY_VERSION ||--o{ TERRITORIAL_MAPPING : "mapeia"
    TERRITORY_VERSION ||--o{ TERRITORY_VERSION : "mapeada-para"

    %% ============ CONTEÚDO E FONTES ============
    SOURCE ||--o{ SOURCE_ACCESS_POLICY : "política"
    SOURCE ||--o{ SOURCE_COLLECTION : "coletas"
    SOURCE ||--o{ SOURCE_UPDATE_HISTORY : "histórico"
    SOURCE ||--o{ SOURCE_CLAIM : "afirma"
    SOURCE ||--o{ DOCUMENT_SOURCE : "documentos"

    DOCUMENT ||--o{ DOCUMENT_VERSION : "versões"
    DOCUMENT_VERSION ||--o{ DOCUMENT_EXTRACTION : "extrações"
    DOCUMENT_EXTRACTION ||--o{ DOCUMENT_VALIDATION : "validações"
    DOCUMENT ||--o{ DOCUMENT_SOURCE : "fontes"

    SOURCE_CLAIM }o--|| SOURCE : "fonte"
    SOURCE_CLAIM }o--o| TERRITORY_VERSION : "território-opcional"
    SOURCE_CLAIM }o--|| ENTITY_REF : "sobre entidade"

    POLITICAL_EVENT ||--o{ EVENT_ENTITY_LINK : "envolve"
    EVENT_ENTITY_LINK }o--|| ENTITY_REF : "entidade"
    PUBLIC_STATEMENT }o--|| SOURCE : "fonte"
    ELECTION_PROPOSAL }o--|| DOCUMENT : "documento"

    %% ============ SINAIS PÚBLICOS E PREDIÇÃO (v1.3) ============
    SOCIAL_PLATFORM ||--o{ SOCIAL_PUBLICATION : "publica"
    SOCIAL_PUBLICATION ||--o{ PUBLICATION_ENTITY_LINK : "menciona"
    SOCIAL_PUBLICATION ||--o{ CONTENT_ANALYSIS : "analisada"
    PUBLICATION_ENTITY_LINK }o--|| ENTITY_REF : "entidade"
    ATTENTION_METRIC }o--|| ENTITY_REF : "agrega"
    ATTENTION_METRIC }o--o| TERRITORY_VERSION : "território (só evidência)"
    MENTION_TERRITORY_LINK }o--|| TERRITORY_VERSION : "localização evidenciada"

    PREDICTION_MODEL ||--o{ PREDICTION_RUN : "executa"
    PREDICTION_RUN ||--o{ PREDICTION_ESTIMATE : "estima"
    PREDICTION_ESTIMATE }o--|| ENTITY_REF : "candidato/partido"
    PREDICTION_ESTIMATE }o--o| TERRITORY_VERSION : "território opcional"
    PREDICTION_RUN ||--o{ PREDICTION_SCENARIO : "cenários"
    BACKTEST_RESULT }o--|| PREDICTION_RUN : "avalia"
    BACKTEST_RESULT }o--|| ELECTORAL_RESULT : "vs oficial"
    POLLING_SURVEY }o--o| ENTITY_REF : "intenção medida"

    %% ============ PESQUISA / IA ============
    RESEARCH_SESSION ||--o{ RESEARCH_QUERY : "perguntas"
    RESEARCH_QUERY ||--o{ RESEARCH_ANSWER : "respostas"
    RESEARCH_ANSWER ||--o{ RESEARCH_CITATION : "citações"
    RESEARCH_CITATION }o--|| ENTITY_REF : "cita"

    %% ============ GOVERNANÇA ============
    ADMIN_USER }o--|| ROLE : "papel"
    ROLE ||--o{ PERMISSION : "permissões"
    ADMIN_USER ||--o{ AUDIT_LOG : "ações"
    ENTITY_REF ||--o{ AUDIT_LOG : "auditado"
    ENTITY_REF ||--o{ PUBLICATION_STATUS : "estado"
    ENTITY_REF ||--o{ VALIDATION_RECORD : "validações"
```

## 2. Notas de cardinalidade e integridade

| Relação | Cardinalidade | Regra |
|---|---|---|
| Person → Candidacy | 1:N | Uma pessoa, muitas candidaturas (diferentes eleições/partidos) |
| Candidacy → Election | N:1 | Cada candidatura pertence a uma eleição |
| Candidacy → Party/Coalition | N:0..1 | Opcional — pode ser independente |
| Candidacy.status | enum | `announced→pre_candidate→filed→admitted→elected/not_elected` |
| ElectoralResult → TerritoryVersion | N:1 | **Sempre** a versão vigente na data da eleição |
| ElectoralResult → Party/Candidate | N:0..1 | Resultado pode ser por partido OU candidato |
| ElectoralResult.version | enum | `provisional→final` (+`rectified` via supersedes) |
| GeographicUnit → TerritoryVersion | 1:N | Cada alteração administrativa = nova versão |
| SourceClaim → Source | N:1 | **Obrigatório** — sem fonte não há claim |
| SourceClaim → TerritoryVersion | N:0..1 | Só quando localização verificada; null = desconhecido |
| ResearchCitation → entidade | N:1 | FK obrigatória — só registos existentes |
| Document → DocumentVersion | 1:N | Versões imutáveis |

## 3. Entidade virtual `ENTITY_REF`

Para proveniência polimórfica, `SourceClaim`/`EventEntityLink`/`ResearchCitation`/`AuditLog`/`PublicationStatus`/`ValidationRecord` referenciam qualquer entidade via `(entity_type, entity_id)` — implementado como tabela de ligação ou colunas polimórficas conforme DDL.

## 4. Distinções críticas do modelo

- **Person ≠ Candidate**: `Candidate` é `Person` + contexto eleitoral (ballot name); nem toda pessoa é candidata.
- **Candidacy ≠ Mandate**: candidatura é tentativa eleitoral; mandato é cargo efetivamente exercido.
- **TerritoryVersion ≠ GeographicUnit**: a unidade é estável; a versão carrega a geometria/vigência da época.
- **SourceClaim ≠ fact**: uma claim é uma afirmação *atribuída a uma fonte* — só vira fact público após `verified` + `published`.
