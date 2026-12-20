# Domínio e modelo de dados do AEI

> ⚠️ **PARCIALMENTE OBSOLETO (2026-12-19):** este documento reflete a visão anterior (previsão via menções em redes sociais). O **modelo de domínio oficial** é `../data/DOMAIN_MODEL.md` (ADR 0010), derivado da especificação v1.2 + módulo 2027. Mantido como histórico — as secções de eventos Kafka e modelo preditivo aplicam-se apenas ao pós-MVP.
>
> Estado original: proposta para discussão.

## 1. Conceitos de domínio

| Conceito | Definição |
|---|---|
| **Fonte** | Uma rede social ou canal de dados (Facebook, X, TikTok...). Cada fonte tem um conector próprio atrás de uma interface comum `IContentSource`. |
| **Conteúdo bruto** | Publicação/post/menção recolhida de uma fonte, tal como veio, com metadados (fonte, autor anonimizado, timestamp, localização declarada se existir, métricas públicas: likes, partilhas, alcance). |
| **Conteúdo processado** | Conteúdo bruto após limpeza, deduplicação, anonimização e normalização (português de Angola, gírias, nomes de partidos). |
| **Sinal** | Resultado da análise de IA sobre um conteúdo: sentimento, tópicos, entidades (partidos, candidatos, províncias), intenção de voto implícita. |
| **Agregado** | Consolidação de sinais por dimensões: tempo, província, partido, tópico. É a unidade que alimenta o modelo preditivo. |
| **Previsão** | Estimativa de resultado eleitoral: % de voto por partido e por província, com intervalo de confiança e data de emissão. Versionada — nunca se sobrescreve. |
| **Eleição** | Objeto de referência: data, tipo (presidenciais, autárquicas, etc.), fonte oficial de resultados. |
| **Realidade** | Resultados oficiais de uma eleição, importados para calibração e validação. |

## 2. Modelo de dados PostgreSQL (rascunho)

Esquema `aei` com as seguintes tabelas principais (nomes e campos a refinar):

```sql
-- Referência política e eleitoral
parties            (id, name, acronym, color, active)
candidates         (id, name, party_id, province_id?)
provinces          (id, name, code_ibge_equiv)      -- 18 províncias de Angola
municipalities     (id, name, province_id)
elections          (id, type, scheduled_date, official_source)
official_results   (id, election_id, party_id, province_id, votes, pct)

-- Conteúdo
raw_contents       (id, source, external_id, author_hash, text_raw,
                    posted_at, geo_hint, metrics jsonb, collected_at)
                    UNIQUE(source, external_id)
processed_contents (id, raw_id, text_clean, lang, dedup_hash,
                    party_mentions jsonb, province_mentions jsonb)
signals            (id, content_id, sentiment, topics jsonb,
                    entities jsonb, vote_intent, model_version, created_at)

-- Agregação e previsão
aggregates         (id, election_id?, dimension, dimension_value,
                    period, metrics jsonb, computed_at)
predictions        (id, election_id, party_id, province_id, pct_est,
                    ci_lower, ci_upper, model_version, emitted_at)
                    -- append-only: cada emissão é uma linha nova
prediction_runs    (id, model_version, config jsonb, started_at, finished_at)
```

Princípios:
- `predictions` é **append-only** — histórico completo de previsões para auditoria e scoring.
- `author_hash` = hash irreversível do autor; nunca guardar IDs de utilizador em claro.
- `signals.model_version` permite reprocessar e comparar versões de IA.

## 3. Contratos de eventos (Kafka)

Dois tópicos principais propostos:

**`aei.content.raw`** — publicado pelos coletores:
```json
{
  "event_id": "uuid",
  "source": "facebook|x|tiktok",
  "external_id": "...",
  "author_hash": "...",
  "text": "...",
  "posted_at": "ISO-8601",
  "metrics": {"likes": 0, "shares": 0, "reach": 0},
  "geo_hint": "province-code?|null",
  "collected_at": "ISO-8601"
}
```

**`aei.content.enriched`** — publicado pelo worker de processamento (saída de limpeza + sinais de IA):
```json
{
  "content_id": "uuid",
  "text_clean": "...",
  "sentiment": "positive|negative|neutral",
  "topics": ["economia", "saude"],
  "entities": {"parties": ["MPLA"], "provinces": ["luanda"]},
  "vote_intent": {"MPLA": 0.7, "UNITA": 0.1},
  "model_version": "sent-v1"
}
```

Filas RabbitMQ (MassTransit) para trabalho interno dos workers .NET (ex.: `ingest-content`, `aggregate-daily`).

## 4. Modelo preditivo — abordagem

Sem código ainda; a metodologia será um ADR próprio. Esboço:

1. **Sinais de entrada**: menções por partido, sentimento líquido, alcance/viralização, distribuição provincial.
2. **Modelo base**: regredir intenção de voto observada em sondagens/referendos anteriores sobre os sinais — quando existirem dados históricos suficientes.
3. **Fallback inicial**: índice composto de menções ponderado por alcance e sentimento, calibrado manualmente contra resultados de 2022.
4. **Saída**: % estimada por partido/província + intervalo de confiança bootstrap + explicação dos principais fatores.
5. **Regra editorial**: toda previsão publicada inclui data, modelo, fontes e incerteza.

## 5. Questões em aberto

- Granularidade provincial dos dados: a maioria das redes não dá GPS; como inferir província (texto, hashtags, páginas regionais)?
- WhatsApp: sem API de leitura — exclusão ou fonte indireta?
- Histórico: não há dados de 2022 em redes arquivados — como obter retrospetiva para treinar/calibrar?
- Frequência de agregação: diária? por evento (comícios, debates)?
