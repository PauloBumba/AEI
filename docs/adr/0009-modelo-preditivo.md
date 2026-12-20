# ADR 0009 — Modelo preditivo: metodologia de previsão de resultados

- **Estado:** **Aceite — reativado em 2026-12-19**. Nova direção do produto: o AEI é uma plataforma de inteligência eleitoral preditiva para Angola 2027. Previsões são produto — com metodologia, incerteza e validação. Substitui a suspensão anterior.
- **Data:** 2026-12-19
- **Decisores:** Paulo

## Contexto

O output central do AEI é a **estimativa de cenários de resultados** por candidato/partido (e território quando o modelo cobrir) para o ciclo 2027. A pergunta difícil não é técnica (regressão é fácil) mas **metodológica**: sinais de redes sociais não são uma amostra representativa do eleitorado.

Regra fundamental do produto: **menções, sentimento e intenção de voto não são a mesma coisa** — estimativas são calibradas com resultados históricos e pesquisas representativas quando existirem; a plataforma apresenta incerteza.

## Abordagem em camadas

### Camada 1 — Sinais (o que medimos)

Por entidade × território × período × plataforma:
- Volume de menções (contagem, deduplicada)
- Sentimento líquido (positivas − negativas)
- Alcance/engagement (partilhas, reações — proxy de intensidade)
- Narrativas dominantes (tópicos via pgvector)
- Velocidade de propagação (menções/hora — momentum)
- Distribuição territorial **somente com evidência**

### Camada 2 — Índice de atenção (v1, sem ML pesado)

```
Índice(entidade, território, dia) =
    w1·menções_normalizadas + w2·sentimento_líquido + w3·alcance + w4·momentum
```

Pesos `w` calibrados contra resultados de 2022 e sondagens públicas disponíveis — o grande problema: **não temos arquivo de redes de 2022**. Opções:
- Reconstruir retrospetivamente via APIs (limitado)
- Usar sondagens públicas como âncora de calibração
- Começar com pesos igualitários e ajustar com dados prospectivos de 2027

### Camada 3 — Modelo estatístico/ML (v2, com dados)

Quando houver dados suficientes do ciclo 2027 + resultados oficiais:
- Regressão hierárquica (entidade × território) com efeitos aleatórios
- Ou gradient boosting sobre sinais agregados
- Sempre com **intervalo de confiança** (bootstrap sobre agregados)
- Calibração com `PollingSurvey` (pesquisas representativas) quando existirem

### Camada 4 — Publicação

- `PredictionRun`/`PredictionEstimate` **append-only**; cada emissão versionada com `model_version`.
- Comparação retrospetiva: erro médio absoluto vs. resultados oficiais (`BacktestResult`).
- **Histórico de acertos/falhas público** — credibilidade vem de acertar E de errar honestamente.
- Incerteza alta é mostrada como incerteza; "dados insuficientes" é um resultado válido.

## Riscos metodológicos (declarados publicamente)

1. **Viés de cobertura**: quem está no Facebook ≠ eleitorado; zonas rurais sub-representadas.
2. **Bots e astroturfing**: contas falsas inflam menções — detetor de inautêntico é subprojeto próprio.
3. **Virality ≠ voto**: tema viral pode não converter em voto.
4. **Shy voter / silêncio**: sentimento online pode não refletir voto secreto.
5. **Localização ≠ autoria**: localização de publicação não prova localização do autor.

## Regras de apresentação (obrigatórias — spec §5E.4)

- Toda previsão exibe metodologia, data do modelo, intervalo de incerteza e fontes.
- Nunca apresentada como resultado oficial.
- Menções/sentimento nunca convertidos em intenção de voto sem calibração documentada.

## Consequências

- **Positivas:** produto diferencial real; metodologia honesta e publicável; caminho claro v1→v2.
- **Negativas:** previsões iniciais terão incerteza alta — gerir expectativas; depende de aprovações de API (B6) e de dados históricos limitados.
- **Gestão de expectativas:** o AEI pode demorar a ter previsões calibradas — o produto deve estar preparado para dizer "dados insuficientes".

## Pendências

- Obter resultados oficiais 2022 (B5) para calibração mínima.
- Levantar sondagens públicas angolanas como âncora (`PollingSurvey`).
- Aprovações de API das plataformas (B6 e equivalentes).
- Golden dataset de sinais (~500–1000 exemplos rotulados) — primeira tarefa prática de IA.
- Estudo de detetor de bots/comportamento inautêntico.
