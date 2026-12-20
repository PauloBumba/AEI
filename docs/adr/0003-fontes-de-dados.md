# ADR 0003 — Fontes de dados e viabilidade por rede social

- **Estado:** Aceite — **revisto em 2026-12-19 (v1.3)**: redes sociais e internet passam a ser **fonte primária** do AEI (plataforma preditiva 2027). A coleta é parte do produto desde a arquitetura — conectores com `terms_reviewed`/`approval_status`; fonte sem aprovação documentada não vai para produção. Fontes oficiais/documentos continuam como âncora de calibração. Ver `../product/CONTENT_COLLECTION_PLAN.md`.
- **Data:** 2026-12-19
- **Decisores:** Paulo

## Contexto

O output do AEI (previsão eleitoral) depende inteiramente da qualidade e legalidade das fontes. Bloqueios herdados: B5 (fonte oficial de resultados), B6 (aprovação Meta). Decisão de produto: multi-fonte desde o início.

## Análise por fonte

| Fonte | Acesso técnico | Viabilidade em Angola | Riscos |
|---|---|---|---|
| **Facebook/Meta** | Graph API oficial (páginas públicas, grupos públicos limitados); CrowdTangle descontinuado | Maior penetração política; partidos e mídia ativos | Requer aprovação Meta (B6); API não dá tudo; termos restritivos a "pesquisa" |
| **X/Twitter** | API paga (níveis Free/Basic/Pro); Free muito limitado | Uso político crescente mas menor que Facebook | Custo; amostragem; termos proíbem treino de modelos em alguns planos |
| **TikTok** | API oficial limitada a conteúdo próprio; pesquisa só via parceiros | Crescimento rápido entre jovens | API pública praticamente não serve para monitorização |
| **WhatsApp** | **Sem API de leitura** — apenas Business API para envio | Canal político mais importante em Angola | Inviável como fonte direta; possível proxy indireto (debates públicos replicados) |
| **Notícias/web** | RSS, scraping (com cuidado legal), APIs de notícias | Complementar essencial | Scraping pode violar ToS; preferir RSS/licenças |
| **YouTube** | Data API (comentários, transcrições) | Debates e comícios em vídeo | Comentários = bom sinal de sentimento |

## Proposta

1. **Fase 2 começa com Facebook + notícias/web** — as duas fontes com melhor relação viabilidade/valor.
2. **X entra quando houver orçamento de API** — estudar tier Basic.
3. **TikTok e WhatsApp ficam como "fontes indiretas"**: monitorizar debate público (notícias, Facebook) em vez dos canais fechados.
4. **Fonte oficial de resultados** (B5): CNE de Angola como fonte primária; preparar importador genérico.
5. Cada conector regista `source`, `terms_reviewed`, `approval_status` — fonte sem aprovação documentada não vai para produção.

## Consequências

- **Positivas:** escopo realista; evita construir sobre fontes inviáveis.
- **Negativas:** cobertura enviesada (Facebook≠Angola inteiro); WhatsApp — o canal mais importante — fica de fora.
- A viés de cobertura deve ser **declarado nas previsões** (limitação metodológica publicada).

## Pendências

- Submeter pedido de aprovação Meta (B6) — ação do Paulo.
- Identificar fonte oficial de resultados (B5).
- Avaliar custo da API X.
- Estudo legal: scraping de notícias em Angola/Moçambique.
