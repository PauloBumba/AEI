# AI Providers — seleção, fallback e previsão

## 1. Providers de IA configuráveis pelo admin

O sistema NÃO fica preso a um modelo. O admin define providers na plataforma (`AdminUsers`/config), por ordem de preferência:

| Provider | Uso | Custo | Notas |
|---|---|---|---|
| `devin-swe2-dev` | desenvolvimento/teste | — | análise manual do agente |
| `ollama-local` | produção self-hosted | hardware | privado, sem tokens, mais lento |
| `gemini-2.0-flash` | nuvem Google AI Studio | por token | rápido, barato, precisa key |
| `gpt-4o-mini` | nuvem OpenAI | por token | alternativa |

### Cadeia de fallback (ordem configurável)

```
pedido de análise
  → provider primário (ex.: ollama-local)
      ├─ OK → resultado
      ├─ timeout/erro → provider secundário (gemini)
      ├─ quota/tokens esgotados → provider terciário (outro)
      └─ todos falham → fila de retry + DLQ + alerta no dashboard
```

Regras:
- **Token/quota acabou** → cai automaticamente para o próximo provider (o utilizador nunca vê erro)
- Cada `ContentAnalysis` grava `ModelVersion` real — saber sempre QUEM analisou
- Rate limit por provider (`aei:llm:ratelimit:<provider>` no Redis)
- Cache semântico partilhado — se ollama e gemini analisam o mesmo texto, o segundo reutiliza

## 2. Metodologia preditiva — o que tens de computar

### 2.1 Base: percentagens por população

Angola tem ~36M habitantes (2024). Todo o sinal social é **amostra não-representativa** — convertemos para percentagem do universo:

```
sinal_bruto (menções, engagement)
  → normalizar por população da província (~proporcional aos habitantes)
  → peso provincial = pop_província / pop_total
  → estimativa nacional = Σ (sinal_província × peso_província)
```

`GeographicUnit.population` alimenta isto — sem população, um post de Luanda (6.9M) pesa igual a um de Cuando (200k), o que é errado.

### 2.2 Agregação temporal — dia, semana, mês

`AttentionMetric.WindowStart/End` já suporta janelas. Camadas:

| Janela | Para quê | Refresh |
|---|---|---|
| **Por hora** | detetar spikes (escândalo, debate) | contínuo |
| **Por dia** | tendência diária, comparação dia-a-dia | nightly |
| **Por semana** | suavização, remover ruído de fim de semana | weekly |
| **Por mês** | ciclo de campanha, comparação mensal histórica | monthly |

### 2.3 Comparação histórica — "como estava no mesmo mês de 2022?"

Angola não tem arquivo de redes de 2022 — mas tem **resultados oficiais 1992–2022**. O modelo aprende:

```
para cada província:
  atenção_2027(mês m) vs resultado_2022(mês equivalente)
  → correlação histórica atenção→voto (por província e nacional)
  → backtest: "se em 2022 a atenção fosse assim, qual seria o voto?"
```

### 2.4 O que a previsão final combina

```
previsão = w1·atenção_normalizada(população)
         + w2·sondagens (âncora forte, quando existirem)
         + w3·histórico eleitoral (resultados passados)
         + w4·incumbência/estrutura partidária
         ± incerteza (intervalo, nunca ponto único)
```

Pesos `w` são **aprendidos por backtesting** — o modelo que melhor "prevê" 2017/2022 ganha mais peso. Sem dados suficientes → incerteza alta declarada.

## 3. O que o admin controla na plataforma

- Providers de IA ativos + ordem de fallback
- Modelo padrão por tarefa (sentimento rápido vs. análise profunda)
- Orçamento de tokens/mês por provider (alerta ao atingir X%)
- Fontes de dados ativas (quais plataformas coletar)
- Publicação de previsões (draft → revisão → published, com AuditLog)
