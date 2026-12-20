# AEI — Especificação de Previsões Eleitorais (Entrega 8)

> Escopo: índice de atenção digital → indicadores eleitorais → modelo estatístico calibrado → cenários, estimativas e intervalos de incerteza → backtesting. **Não inclui** a coleta em si (Entrega 7) nem dashboards (Entrega 4 — consomem estas saídas).
> Regras metodológicas invioláveis (PRODUCT_VISION v1.3, ADR 0009):
> 1. **Índice de atenção digital NÃO é intenção de voto** — mede visibilidade/engajamento, nunca voto.
> 2. Menções ≠ votos; localização de publicação ≠ localização do autor; engajamento ≠ apoio.
> 3. Toda estimativa tem **intervalo de incerteza** visível e nota metodológica.
> 4. Previsões são **rotuladas como previsões** — nunca apresentadas como resultados oficiais.
> 5. **Track record público** de acertos e falhas do modelo.

## 1. Pipeline preditivo

```
Sinais coletados (Ent.7)          Dados históricos (Ent.2)
        │                                │
        ▼                                ▼
┌─────────────────────────────────────────────┐
│ 1. Índice de Atenção Digital (v1)           │
│    publicações, engajamento, sentimento,    │
│    temas — por entidade/território/janela    │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│ 2. Indicadores eleitorais                   │
│    atenção relativa, momentum, distribuição │
│    territorial (com nível de confiança)     │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│ 3. Modelo estatístico calibrado             │
│    calibrado com resultados históricos +   │
│    pesquisas representativas disponíveis    │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│ 4. Saídas: estimativas + cenários +         │
│    intervalos de incerteza + incerteza      │
│    documentada + backtesting                │
└─────────────────────────────────────────────┘
```

## 2. Índice de Atenção Digital (v1)

Medida composta por entidade (candidato/partido/tema), território e janela temporal:

| Componente | Fonte | Observação |
|---|---|---|
| Volume de publicações | `SocialPublication` | Contagem por plataforma/termo |
| Engajamento total | `EngagementMetrics` | Curtidas+partilhas+comentários+views |
| Sentimento/posicionamento | `ContentAnalysis` | Score -1..1 com confiança do modelo |
| Distribuição territorial | `AttentionMetric` + georreferenciação | **Com nível de confiança** — nunca assumir |
| Temas em destaque | `ContentAnalysis.topics` | Classificação temática |

**Saída**: `AttentionMetric` (scope, janela, contagens, engajamento, sentimento) — matéria-prima, não previsão.

## 3. Indicadores eleitorais

Derivados do índice, **explicitamente rotulados como atenção**:

- Atenção relativa entre entidades (share of attention).
- Momentum temporal (variação da atenção).
- Cobertura territorial da atenção (qual província fala de quê — com confiança).
- Correlação atenção↔resultado histórico (para calibrar, não para afirmar causalidade).

## 4. Modelo calibrado

- **Dados de calibração** (todos com proveniência): resultados oficiais 1992–2022 (Ent.2), dados territoriais, pesquisas representativas disponíveis (`PollingSurvey`), e o próprio índice de atenção quando houver histórico de coleta.
- **Métodos**: estatística descritiva + regressão + ML (scikit-learn/XGBoost; PyTorch se justificado) — Python, fora do .NET.
- **Validação**: backtesting obrigatório — treinar em ciclos passados, prever resultados conhecidos, medir erro (MAE/RMSE) por `BacktestResult`.
- **Incerteza**: intervalos de confiança/previsão sempre; cenários com probabilidades e premissas explícitas (`PredictionScenario`).

## 5. Saídas públicas (`/2027/previsoes`)

| Elemento | Regra de apresentação |
|---|---|
| Estimativa pontual | Com intervalo (ex.: 45% [38–52]) |
| Cenários | Nome + premissas + probabilidade |
| Nota metodológica | Fontes, método, limitações, data do modelo |
| Track record | Acertos/falhas de previsões anteriores, públicas |
| Disclaimer | "Estimativa com incerteza — não é resultado oficial" |

Entidades: `PredictionModel`, `PredictionRun`, `PredictionEstimate`, `PredictionScenario`, `BacktestResult`, `PollingSurvey`.

## 6. Limitações honestas (declaradas publicamente)

1. Sem arquivo de redes de 2022 → primeiras estimativas terão **incerteza alta**; o modelo declara isso.
2. Cobertura de APIs limitada → viés amostral de plataformas.
3. Bots/astroturfing podem distorcer atenção — deteção é fase posterior.
4. Relação atenção→voto é **fraca e instável** — o modelo calibra empiricamente e reporta a qualidade do ajuste (R², erros de backtest) em vez de prometer precisão.
5. Se dados forem insuficientes, a saída honesta é "dados insuficientes para estimar" — nunca um número inventado.

## 7. Critérios de conclusão da Entrega 8

- [ ] Índice de atenção v1 calculado sobre dados reais coletados (depende Ent.7 + credenciais)
- [ ] Modelo calibrado com resultados históricos + pesquisas disponíveis
- [ ] Backtesting executado com métricas publicadas (`BacktestResult`)
- [ ] Estimativas com intervalos de incerteza e cenários
- [ ] Página `/2027/previsoes` com disclaimers e track record
- [ ] **Bloqueios**: B5 (resultados oficiais), B6 (credenciais de coleta), dados de pesquisa representativa (a catalogar)
