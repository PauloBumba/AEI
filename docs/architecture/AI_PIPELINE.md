# AEI — Pipeline de IA (AI Engine)

> NLP, LLM, embeddings, sentimento, entidades, tópicos e modelos preditivos. Integra com `EVENT_DRIVEN_ARCHITECTURE.md` e ADR 0005/0009.

## 1. Três áreas de IA

| Área | Responsabilidade | Tecnologias |
|---|---|---|
| **NLP** | Entender publicações/documentos | Python, Transformers, spaCy |
| **LLM** | Extrair/interpretar informação | Ollama, vLLM, OpenAI, Gemini |
| **ML** | Estimar cenários e tendências | scikit-learn, XGBoost, PyTorch |

> O .NET controla domínio/processos; **Python executa o trabalho especializado de IA/ML** — não colocar NLP/ML dentro do backend .NET.

## 2. Processamento de uma publicação (10 passos)

1. Recebe publicação (Kafka → RabbitMQ).
2. Identifica idioma e limpa conteúdo.
3. Identifica pessoas, partidos, candidatos, organizações (NER).
4. Classifica assunto: economia, saúde, educação, política, segurança…
5. Analisa sentimento e posicionamento (quando tecnicamente possível).
6. Identifica eventos e tendências.
7. Associa território **somente com evidência suficiente** (confiança declarada).
8. Gera embeddings para pesquisa semântica (pgvector).
9. Persiste resultados e indicadores.
10. Atualiza modelos analíticos (`model_version`).

## 3. Seleção de modelos e inferência

- **Local primeiro:** Ollama/vLLM — privacidade e custo zero.
- **Externo configurável:** OpenAI/Gemini como fallback por tarefa (decisão registada).
- **`model_version` em cada saída** — reprocessamento seguro quando modelo muda.
- **Controle de concorrência por modelo** — GPU limitada → filas e limites próprios.
- **Timeout + circuit breaker + DLQ-reprocessamento** — falha de provider nunca perde conteúdo.

## 4. Embeddings e pgvector

- Modelo de embeddings: candidato bge-m3/multilingual-e5 — **decisão pendente do golden dataset**.
- Vetores em `pgvector`; Research Desk faz similaridade sobre documentos/registos existentes.
- Citações só de registos existentes — IA nunca inventa fontes.

## 5. Inteligência eleitoral (o que a arquitetura permite)

- Análise histórica 1992/2008/2012/2017/2022 (base de calibração).
- Monitoramento de candidatos, partidos e assuntos por plataforma.
- Análise das **21 províncias** + evidência territorial fundamentada.
- Indicadores temporais e territoriais.
- **Backtesting** com eleições anteriores.
- Modelos estatísticos/ML → cenários e estimativas 2027.
- **Intervalos de incerteza** e metodologia documentada.

## 6. Distinções metodológicas obrigatórias

| Conceito | Significado |
|---|---|
| Atenção digital | Menções/alcance — não é voto |
| Sentimento | Polaridade do conteúdo — não é intenção |
| Engajamento | Partilhas/reações — proxy de intensidade |
| Opinião pública | Inferência — requer amostra representativa |
| **Intenção de voto** | Só via pesquisas representativas (`PollingSurvey`) |

> **Menções nunca são convertidas automaticamente em votos.** Atribuição territorial exige evidência e nível de confiança — localização de publicação ≠ localização do autor.

## 7. Calibração e validação

- Estimativas combinam sinais digitais + resultados oficiais históricos + pesquisas representativas quando existirem.
- Incerteza sempre visível; "dados insuficientes" é resultado válido.
- `BacktestResult` compara estimativa vs. oficial; histórico de acertos/falhas público.

## 8. Golden dataset (primeira tarefa prática de IA)

- ~500–1000 exemplos rotulados por tarefa (sentimento, entidades, temas).
- Decide: modelo de embeddings, LLM local vs. externo, qualidade para português de Angola.
- Métricas por modelo; alerta de regressão.
