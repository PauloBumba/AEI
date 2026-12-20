# ADR 0010 — Modelo de domínio consolidado

- **Estado:** Aceite (modelo conceitual)
- **Data:** 2026-12-19
- **Decisores:** Paulo + auditoria Fase 1
- **Substitui:** modelo implícito em `DOMAIN_AND_DATA.md` (previsão/redes sociais)

## Contexto

A auditoria (`docs/auditoria/AEI_PROJECT_AUDIT.md`, problemas D3–D5, contradições C1/C3) detetou **três modelos de dados divergentes**: `DOMAIN_AND_DATA.md` (previsão via menções), `FUNCTIONAL_SPECIFICATION.md` §8 (entidades funcionais) e `ELECTION_2027_SPEC.md` §4 (entidades do ciclo). Nenhum continha todas as entidades aprovadas.

## Decisão

Adotar **um único modelo de domínio oficial** em `docs/data/DOMAIN_MODEL.md`, derivado da especificação funcional v1.2 + módulo 2027, com estes pilares:

1. Pessoa ≠ Candidato ≠ Candidatura ≠ Cargo (conceitos separados, temporalidade explícita).
2. Toda afirmação tem `Source`/`SourceClaim` com proveniência completa.
3. Geografia histórica via `TerritoryVersion` — resultados ligam-se à divisão vigente na época.
4. Resultados versionados (provisório/definitivo/retificado), nunca update destrutivo.
5. IA só cita registos existentes (`ResearchCitation` com FK obrigatória).
6. Entidades de previsão/menções de redes sociais ficam **adiadas pós-MVP**, representadas como `SourceClaim` quando retomadas.

## Consequências

- **Positivas:** fim das contradições; base única para DDL, API e frontend; cobre 2027 + história.
- **Negativas:** `DOMAIN_AND_DATA.md` fica parcialmente obsoleto (mantido como histórico, marcado); exige revisão dos ADRs 0004/0005/0009.
- O DDL físico será gerado a partir deste modelo na Entrega 1/2 — não antes.

## Notas

- `TerritoryVersion` usa PostGIS para geometria, mas a modelagem conceitual não depende da tecnologia.
- Cardinalidades detalhadas e DDL ficam para `DATA_DICTIONARY.md` e migrations futuras.
