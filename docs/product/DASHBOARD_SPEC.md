# AEI — Especificação de Dashboards Públicos

> Todos os dashboards são **públicos, sem login**. Cada indicador mostra fonte, período, metodologia e limitações. Regra: **nunca** apresentar métricas de redes sociais como intenção de voto ou previsão.

## 1. Tipos de indicador (separação obrigatória)

| Tipo | Base | Exemplo | Aviso na UI |
|---|---|---|---|
| **Oficial** | Resultados CNE, estatísticas oficiais | % de votos, comparecimento | "Fonte: CNE" |
| **Documental** | Documentos, registos | Nº de partidos, candidatos | "Fonte: registo" |
| **Atenção pública** | Menções em fontes autorizadas | Nº de menções, temas | "Indicador de atenção — não é intenção de voto" |
| **Estimativa preditiva** (v1.3) | Modelo do AEI sobre sinais | % estimada por candidato | "Estimativa do AEI — ver metodologia e incerteza" |
| **Derivado** | Cálculo do AEI sobre dados validados | Variação entre eleições | "Metodologia: /metodologia" |

## 2. Dashboards

### 2.1 Visão geral (home `/`)

> Composição e aparência da homepage: ver `VISUAL_DIRECTION.md` §2 (bloco a bloco) — este §2.1 mantém o conteúdo mínimo obrigatório.

- Identidade do AEI + busca global.
- Eleições disponíveis (com estado de dados).
- Indicadores publicados (só reais; "em preparação" se vazio).
- Mapa de Angola (se geografia validada).
- Documentos recentes, acontecimentos.
- Acesso ao Research Desk.

### 2.2 Histórico eleitoral (`/indicadores`, `/resultados`)

- Comparação entre eleições: participação, votos por partido, evolução.
- Resultados por território (quando dados existirem).
- Filtros: eleição, ano, tipo, partido, província, município.
- Toda célula/figura com fonte e estado de validação.

### 2.3 Território (`/geografia`, painéis)

- Mapa nacional → província → município (conforme `GEOGRAPHY_STRATEGY.md`).
- Painel por território: resultados por eleição, candidatos/partidos relacionados, acontecimentos locais, cobertura de dados.
- Regra: divisão territorial **da época** da eleição; "sem dados" ≠ zero.

### 2.4 Ciclo 2027 (`/2027` e sub-páginas)

- Estado do ciclo: fase atual (pré/período/votação/pós), marcos oficiais datados.
- Candidaturas por estado (anunciado→admitido→eleito), com fonte.
- Cronologia de acontecimentos e declarações.
- Programas/propostas documentados.
- Resultados (quando publicados): **provisório** vs. **definitivo** sempre etiquetado.

### 2.5 Atenção pública e previsões (v1.3)

- **Atenção pública**: menções por entidade/período/região/plataforma — **somente** com evidência territorial; disclaimer permanente "atenção ≠ intenção de voto".
- **Previsões** (`/previsoes`, `/2027/previsoes`): estimativas de cenários com probabilidade e **intervalo de incerteza**; metodologia, data do modelo e fontes sempre visíveis; histórico de acertos/falhas; "dados insuficientes" é um estado válido.
- Comparação estimativa vs. resultado oficial quando existir (`BacktestResult`).

## 3. Regras de apresentação

1. **Fonte visível** em todo gráfico/tabela (link para `/fontes` ou documento).
2. **Período e unidade** explícitos (votos absolutos vs. %, menções vs. votos — nunca comparados diretamente).
3. **Cobertura** declarada ("dados disponíveis para X de Y municípios").
4. **Ausência honesta**: "sem dados para este território/período" — nunca zero implícito.
5. **Responsivo e acessível**: tabelas com alternativa textual, contraste, navegação por teclado.
6. **Sem métricas simuladas** — se não há dados, a UI diz "em preparação".

## 4. Componentes de UI previstos

- `StatCard` (indicador com fonte), `DataTable` (resultados), `MapView` (PostGIS/GeoJSON), `Timeline` (cronologia), `ComparisonChart` (entre eleições), `CoverageBadge` (% de territórios com dados), `SourceLink`.
