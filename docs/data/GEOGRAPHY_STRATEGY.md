# AEI — Estratégia Geográfica e Histórica

> Modelo conceitual: `docs/data/DOMAIN_MODEL.md` §5. Este documento define a estratégia de modelagem territorial.

## 1. Princípio central

**O território é uma entidade histórica, não um snapshot.** As divisões administrativas de Angola mudaram (ex.: criação de novas províncias, alterações de municípios). O AEI nunca associa um resultado eleitoral à divisão territorial atual sem correspondência documentada.

## 2. Hierarquia

```
Country (Angola)
└── Province (21 províncias — efetivas na data de referência)
    └── Municipality
        └── Commune
            └── City / Locality (entidades geográficas próprias — não são níveis administrativos equivalentes)
```

- `GeographicUnit.type`: `country | province | municipality | commune | city | locality`
- `parent_id` forma a árvore; `code` = identificador estável oficial quando existir (ex.: código INE/ admin).
- Cidade e localidade existem como entidades **mesmo sem dados eleitorais** — a geografia é preservada independentemente dos resultados.

## 3. Vigência territorial (`TerritoryVersion`)

Cada alteração administrativa gera nova versão:

| Campo | Função |
|---|---|
| `geographic_unit_id` | Unidade a que a versão se aplica |
| `valid_from` / `valid_to` | Período de vigência (null `valid_to` = atual) |
| `geometry` | Limites PostGIS (polígono) quando disponíveis |
| `parent_version_id` | Versão do nível superior na mesma época |
| `source_id` | Fonte oficial da divisão (decreto, INE, etc.) |

**Regra:** um `ElectoralResult` referencia `territory_version_id` — a versão vigente na data da eleição, nunca "a província atual".

## 4. Correspondência entre versões (`TerritorialMapping`)

Quando limites mudam (município transfere de província, fusão, divisão):

- `from_version_id` → `to_version_id`, `mapping_type` (`transfer | split | merge | rename | boundary_change`), `note` documentada.
- Permite responder "como comparar Luanda 2012 com Luanda 2022?" de forma honesta.

## 5. Fontes geográficas

| Fonte | Uso | Estado |
|---|---|---|
| Divisões administrativas oficiais (decretos, INE Angola) | Limites e hierarquia | A catalogar — **verificar fonte oficial** |
| PostGIS `geometry` | Mapas e agregação espacial | Quando limites oficiais existirem |
| OpenStreetMap/geoBoundaries | Referência auxiliar | Apenas apoio — não fonte de verdade |

## 6. Regras de uso nos painéis

1. Filtros encadeados: província → município (atualiza conforme a eleição selecionada — a divisão muda por período).
2. Toda visualização territorial indica **período e fonte** da divisão usada.
3. "Cobertura" visível: quantos municípios/províncias têm dados vs. geografia total.
4. Localidades sem dados aparecem como "sem dados" — nunca como zero ou omitidas.

## 7. Questões em aberto

- Fonte oficial das fronteiras históricas de Angola (províncias criadas em 2014? Quais municípios mudaram?).
- Disponibilidade de geometria oficial vs. reconstrução documentada.
- Nível "comuna/cidade/localidade": granularidade real dos resultados oficiais disponíveis (provavelmente só município → gerir expectativa).
