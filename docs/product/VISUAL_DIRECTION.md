# AEI — Direção Visual e Funcional do Portal Público

> **Tipo:** documento de direção (design + experiência) para orientar a implementação do portal público.
> **Versão:** 0.1 — **PROPOSTA, aguarda aprovação humana** (paleta e decisões marcadas em §9).
> **Data:** 2026-12-20.
> **Relacionado:** `FUNCTIONAL_SPECIFICATION.md` §3.1/§4 (rotas e conteúdo oficial) · `DASHBOARD_SPEC.md` (dashboards e componentes) · `GEOGRAPHY_STRATEGY.md` (território) · `PREDICTION_SPEC.md` (previsões) · `TRANSPARENCY.md` (fontes e limitações).

---

## 0. Escopo e limites deste documento

Este documento define **aparência, estrutura de páginas, conteúdo de blocos, comportamento das telas e regras obrigatórias** do portal público.

**O agente implementador pode:** construir layouts, componentes, tokens de estilo, estados de UI e navegação **estrictamente** conforme este documento e a `FUNCTIONAL_SPECIFICATION.md`.

**O agente implementador NÃO pode:**

1. Inventar rotas, páginas ou secções que não estejam neste documento nem em `FUNCTIONAL_SPECIFICATION.md` §3.1.
2. Alterar decisões arquiteturais, modelo de dados, contratos de API ou regras de negócio.
3. Publicar números, séries ou indicadores que não venham de dados reais com fonte identificada.
4. Aprovar valores de paleta, tipografia ou bibliotecas marcados como **pendentes (§9)** — implementar com tokens placeholder e sinalizar.
5. Converter métricas de atenção/intenção em resultados, votos ou previsões.

Conflitos entre este documento e a especificação funcional → **a especificação funcional prevalece**; registar o conflito em §9 para decisão humana.

---

## 1. Identidade visual

### 1.1 Princípio híbrido

O portal combina duas camadas visuais, com papéis distintos e não intercambiáveis:

| Camada | Onde aparece | Aparência | Função |
|---|---|---|---|
| **Institucional clara** | Cabeçalho, hero, blocos editoriais, texto corrido, metodologia, sobre, documentos | Fundo claro, tipografia legível, muito espaço em branco | Confiança, leitura longa, credibilidade institucional |
| **Analítica escura** | Painéis de dados: KPIs, dashboards, mapas, gráficos, séries temporais, filtros | Fundo azul profundo, superfícies elevadas, dados em cor saturada | Foco nos dados, contraste de séries, leitura de instrumento |

Regra: **o dado vive no escuro; a explicação vive no claro.** Um gráfico escuro deve ser sempre acompanhado de texto claro com fonte, período e limitações.

### 1.2 Tom e posicionamento

- O AEI assemelha-se a uma **plataforma profissional de inteligência de dados / observatório eleitoral moderno**.
- **Não é** um portal de notícias (sem manchetes, sem "última hora", sem feed cronológico como estrutura principal).
- **Não é** um site de campanha (sem cores partidárias, sem tom promocional, sem linguagem de mobilização).
- Voz: neutra, precisa, declarativa. Frases curtas. Sem superlativos. Incerteza dita em vez de escondida.

### 1.3 Paleta — PROPOSTA (valores aguardam aprovação, §9)

Paleta inicial sugerida. **Os valores hex abaixo são proposta e devem ser aprovados antes da implementação.** Até lá, implementar como variáveis CSS nomeadas (tokens) com valores placeholder, sem hardcoding nos componentes.

| Token | Nome | Valor proposto | Uso | Estado |
|---|---|---|---|---|
| `--aei-deep-blue` | Azul profundo | `#0B2545` | Fundo dos painéis analíticos escuros, cabeçalho de dashboard | ⏳ pendente aprovação |
| `--aei-institutional-blue` | Azul institucional | `#1D4E89` | Links, botões primários, acentos institucionais, barra de navegação | ⏳ pendente aprovação |
| `--aei-light-gray` | Cinza claro | `#F4F6F8` | Fundo das áreas institucionais claras, cartões | ⏳ pendente aprovação |
| `--aei-white` | Branco | `#FFFFFF` | Superfícies de leitura, cartões sobre fundo cinza | ⏳ pendente aprovação |
| `--aei-gold` | Dourado discreto | `#C9A227` | Acento raro: destaques de documento oficial, marco do ciclo, "fonte verificada". **Nunca** como cor de dados nem de CTA principal | ⏳ pendente aprovação |
| `--aei-data-green` | Verde de dados | `#1B998B` | Série principal em gráficos, valores positivos de cobertura | ⏳ pendente aprovação |

Tokens derivados necessários (valores a definir junto com a aprovação):

| Token | Papel |
|---|---|
| `--aei-surface-dark` | Superfície elevada dentro do painel escuro |
| `--aei-border-dark` / `--aei-border-light` | Bordas de painel e de cartão |
| `--aei-text-primary` / `--aei-text-secondary` / `--aei-text-muted` | Texto sobre claro |
| `--aei-text-on-dark` / `--aei-text-on-dark-muted` | Texto sobre escuro |
| `--aei-warning` / `--aei-error` / `--aei-success` | Estados de UI (não confundir com séries de dados) |
| `--aei-demo` | Marcação obrigatória de **dados fictícios** (§7) |

Regras de cor:

1. **Contraste mínimo WCAG 2.1 AA** (4.5:1 texto normal, 3:1 texto grande e componentes de UI) em ambas as camadas.
2. Nenhuma cor de marca partidária como cor institucional. Séries de partidos em gráficos usam paleta neutra de dados, com legenda e rótulo textual.
3. Cor **nunca** é o único portador de significado (sempre + rótulo, padrão ou ícone).
4. Estados de indisponibilidade (§5, §6) usam `--aei-warning`/`--aei-text-muted`, **nunca** verde de dados.

### 1.4 Tipografia — PROPOSTA (§9)

- Interface e texto: sans-serif neutra (ex.: Inter, Source Sans 3 ou equivalente já disponível no projeto).
- Números em tabelas e KPIs: **tabular nums** (algarismos alinhados).
- Títulos de painel analítico: caixa normal, peso 600; evitar caixa alta em massa.
- Corpo: 16px base; mínimo 14px em tabelas densas. Medida de leitura ≤ 75 caracteres nas áreas institucionais.

### 1.5 Superfícies e elevação

- Área clara: fundo `--aei-light-gray`, cartões brancos, borda 1px, raio 8px, sombra mínima.
- Área escura: fundo `--aei-deep-blue`, painéis com `--aei-surface-dark`, borda sutil, sem sombras fortes — separação por contraste e borda.
- Densidade: dashboards densos (mais informação por ecrã); páginas editoriais arejadas.

### 1.6 Componentes-base (inventário)

Além dos previstos em `DASHBOARD_SPEC.md` §4 (`StatCard`, `DataTable`, `MapView`, `Timeline`, `ComparisonChart`, `CoverageBadge`, `SourceLink`):

| Componente | Papel |
|---|---|
| `SiteHeader` / `SiteFooter` | Navegação pública e rodapé com fontes, metodologia, limitações |
| `HeroPanel` | Bloco de abertura da homepage |
| `StateBlock` | Estados de qualquer componente com dados: `loading` · `ok` · `empty` · `error` (§6) |
| `SourceChip` | Fonte + período + data de atualização, sempre visível junto ao dado |
| `DemoBanner` | Faixa obrigatória de dados fictícios (§7) |
| `FilterBar` | Filtros de eleição/ano/plataforma/território/período |
| `EmptyMessage` | "Sem dados para este território/período" — nunca zero implícito |
| `UncertaintyBadge` | Intervalo de incerteza em estimativas |

---

## 2. Estrutura da página inicial (`/`)

A página inicial é uma experiência completa em blocos. **Nenhum visitante precisa de conta, login ou cadastro.** Todos os blocos são navegáveis até as respetivas áreas.

### 2.0 Cabeçalho e rodapé

- **Cabeçalho:** marca `AEI` + descritor "Angola Election Intelligence — Observatório de dados e inteligência eleitoral de Angola" · navegação pública · busca global.
- **Navegação proposta (rótulos; rotas oficiais entre parênteses):**

| Rótulo | Rota | Estado |
|---|---|---|
| Início | `/` | oficial |
| Eleições | `/eleicoes` | oficial |
| Províncias | `/geografia` | oficial (rótulo proposto) |
| Redes sociais | *a definir* — mais próxima: `/2027/sinais` | ⏳ decisão pendente (§9) |
| Análises | `/indicadores` | oficial (rótulo proposto) |
| Metodologia | `/metodologia` | oficial |

  Acesso adicional no rodapé e/ou menu: `/historia`, `/resultados`, `/partidos`, `/candidatos`, `/pesquisas`, `/previsoes`, `/documentos`, `/research`, `/fontes`, `/sobre`.
- **Rodapé:** objetivos, fontes, transparência e governança (`/sobre`, `/fontes`, `/metodologia`, `/documentos`), aviso "atenção ≠ intenção de voto", data de atualização do portal.

### Bloco de abertura (hero)

- Título: **"Angola sob uma nova perspectiva de dados."**
- Apoio: "Explore a história eleitoral, acompanhe informações públicas e consulte análises sobre o ambiente político-eleitoral angolano."
- Indicadores de contexto: **Dados históricos** · **21 províncias** · **Pesquisa pública** (valores fixos documentais, sem fonte numérica viva).
- Tom: claro (camada institucional).

### Bloco 1 — Indicadores nacionais

Painel **escuro** (camada analítica). Quatro `StatCard`:

| Cartão | Fonte esperada | Estado inicial |
|---|---|---|
| Eleições documentadas | `/api/elections` | `—` · "Sem dados carregados" |
| Províncias disponíveis | `/api/provinces` | idem |
| Fontes monitoradas | catálogo de fontes | idem |
| Conteúdos processados | métricas de coleta | idem |

Regras: cada cartão mostra **fonte, período e data de atualização** quando tem dado. Sem dado → `StateBlock: empty` com texto "Sem dados carregados". **Nunca** fabricar números nem animar contadores sem dados.

### Bloco 2 — Histórico eleitoral

- Título: "Eleições de Angola" · período "1992–2022".
- Cartões/entradas: **1992 · 2008 · 2012 · 2017 · 2022**, cada um com ação **"Consultar"** → `/eleicoes/:id` (ou `/resultados` conforme dado disponível).
- Estados por eleição: com dados / em preparação / sem fonte confirmada (B5) — mostrar o estado, não esconder o cartão.

### Bloco 3 — Inteligência territorial

- Mapa de Angola com as **21 províncias (Lei 14/24)**.
- Microcopy: **"Selecionar província para abrir seu painel territorial."**
- Comportamento: seleção → `/geografia` painel territorial; hover/foco com nome da província; navegação por teclado obrigatória.
- **Geografia:** usar geometria com fonte e período declarados, conforme `GEOGRAPHY_STRATEGY.md`. Asset externo (ex.: SVG do Wikimedia Commons) só após **verificação de licença e atribuição**; preferir GeoJSON oficial/catalogado. Divisões históricas respeitam a vigência da época (§5).

### Bloco 4 — Monitoramento digital

Quatro cartões de plataforma: **Facebook · TikTok · YouTube · X**.
- Subtítulo: "Publicações, assuntos e métricas públicas".
- Cada cartão → área de redes sociais (rota pendente §9) com filtro de plataforma.
- Estados por plataforma: ativa com dados / sem credenciais (B6) / indisponível. **A indisponibilidade de uma plataforma nunca derruba o resto do portal** (§6.4).

### Bloco 5 — Análises

- Título: "Temas e atenção pública".
- Apoio: "Gráficos temporais, comparação de assuntos e evolução de indicadores."
- Gráfico de linhas comparando dois temas (série mensal).
- **Se os dados forem demonstrativos: faixa `DemoBanner` obrigatória** — "Dados fictícios apenas para ilustrar o componente." (§7). Nunca misturar série fictícia com série real no mesmo gráfico.

### Bloco 6 — Pesquisa e relatórios

- Título: "Explore o conhecimento eleitoral".
- Apoio: "Acesso a análises, documentos, fontes, metodologia e relatórios públicos."
- Acessos: `/research` (AI Research Desk público) · `/documentos` · `/fontes` · `/metodologia`.

---

## 3. Mapa completo das páginas

Áreas e páginas do portal público. **Rotas oficiais** conforme `FUNCTIONAL_SPECIFICATION.md` §3.1. Rótulos de navegação são proposta de apresentação; rotas não são alteradas por este documento.

| Área | Páginas e funcionalidades | Rotas oficiais | Estado |
|---|---|---|---|
| **Início** | Visão nacional e destaques (§2) | `/` | a construir conforme §2 |
| **Eleições** | Histórico, resultados, partidos e candidatos | `/eleicoes`, `/eleicoes/:id`, `/resultados`, `/historia`, `/acontecimentos` | oficial |
| **Território** | Angola, 21 províncias e análises territoriais | `/geografia` | oficial |
| **Redes sociais** | Facebook, TikTok, YouTube e X — publicações, assuntos, métricas | ⏳ sem rota oficial; candidata `/2027/sinais` | **decisão pendente (§9)** — não criar rota nova sem aprovação |
| **Candidatos** | Perfis, histórico e informações documentadas | `/candidatos`, `/candidatos/:slug` | oficial |
| **Partidos** | Histórico, candidaturas e resultados | `/partidos`, `/partidos/:slug` | oficial |
| **Inteligência** | Temas, tendências e indicadores | `/indicadores`, `/pesquisas` | oficial |
| **Pesquisa** | AI Research Desk público | `/research` | oficial |
| **Previsões** | Modelos, cenários, incerteza e validação | `/previsoes`, `/2027/previsoes` | oficial |
| **Relatórios** | Publicações, documentos, fontes, metodologia | `/documentos`, `/documentos/:id`, `/fontes`, `/metodologia` | oficial (rótulo "Relatórios" = proposta de menu) |
| **Sobre** | Objetivo, fontes, transparência e governança | `/sobre` | oficial |
| **Ciclo 2027** | Estado do ciclo, sinais, marcos | `/2027`, `/2027/sinais` | oficial |

A administração (`/admin/*`) **não** faz parte do portal público: layout, navegação e autorização próprios (`FUNCTIONAL_SPECIFICATION.md` §3.3).

---

## 4. Comportamento funcional das principais telas

### 4.1 Mapa eleitoral (território)

- Selecionar província → abrir painel territorial.
- Filtrar por **eleição e período**.
- Consultar resultados históricos **com a divisão territorial da época**.
- Identificar fontes e **dados ausentes** (estado "sem dados" ≠ zero).
- Navegação territorial completa: Angola → província → município (quando existir dado), com breadcrumbs.
- Toda visualização territorial indica **período e fonte da divisão usada** (`GEOGRAPHY_STRATEGY.md`).

### 4.2 Monitoramento de redes sociais

- Filtrar por **plataforma, período e assunto** (e candidato/partido/região quando existir — região só com evidência territorial).
- Consultar publicações públicas coletadas, com link para o original.
- Acompanhar visualizações e interações disponíveis.
- Visualizar evolução de atenção digital ao longo do tempo.
- **Distinguir dados indisponíveis de valores zero** — sempre.
- Disclaimer permanente: atenção pública **não** é intenção de voto; métricas de plataforma **não** representam a população.

### 4.3 Central de inteligência (análises)

- Comparar temas e períodos.
- Consultar análises por território.
- Explorar indicadores e relações documentadas — cada indicador com **definição, fórmula, unidade, fonte e período** (`FUNCTIONAL_SPECIFICATION.md` §4.10).
- Abrir relatórios e metodologia a partir do próprio gráfico (`SourceLink`).
- Filtros e detalhamento aplicáveis sempre disponíveis; exportação apenas se já existir na API.

### 4.4 Previsões e cenários

- Consultar versões dos modelos (data do modelo, `model_version`).
- Visualizar cenários e **intervalos de incerteza**.
- Consultar variáveis e metodologia.
- Comparar previsões históricas com resultados observados (backtest público).
- **Regra absoluta:** não transformar atenção digital em intenção de voto; toda estimativa é "Estimativa do AEI — ver metodologia e incerteza"; "dados insuficientes" é resultado válido.

---

## 5. Regras obrigatórias de funcionamento

Estas regras são **contratuais** para o desenvolvedor:

1. Nenhum visitante precisa de conta, login ou cadastro.
2. Todos os dados devem ter **origem identificável**.
3. Cada indicador apresenta **período e data de atualização**.
4. **Dados demonstrativos nunca podem aparecer como dados reais** (§7).
5. Gráficos precisam ter **filtros e detalhamento** quando aplicável.
6. Mapas precisam permitir **navegação territorial**.
7. Resultados históricos devem respeitar as **divisões territoriais da época**.
8. Métricas de redes sociais **não representam automaticamente a população**.
9. Estimativas exibem **metodologia, limitações e incerteza**.
10. A interface deve funcionar em **desktop e dispositivos móveis**.
11. A indisponibilidade de uma rede social **não pode derrubar o resto do portal**.
12. Páginas e relatórios devem possuir **estados de carregamento, erro e ausência de dados**.

Complementos de `DASHBOARD_SPEC.md` §3 (fonte visível, período e unidade explícitos, cobertura declarada, ausência honesta, acessibilidade, sem métricas simuladas) aplicam-se integralmente.

---

## 6. Requisitos de UI transversais

### 6.1 Matriz de estados (obrigatória em todo componente com dados)

| Estado | Comportamento |
|---|---|
| `loading` | Skeleton estável (sem layout shift); sem números falsos |
| `ok` | Dado + `SourceChip` (fonte, período, atualização) |
| `empty` | "Sem dados para este território/período" / "Sem dados carregados" — **nunca** `0` implícito |
| `error` | Mensagem de falha + ação de tentar de novo; nunca apaga o resto da página |
| `partial` | Cobertura declarada: "dados disponíveis para X de Y" |

### 6.2 Responsividade

- Desktop e dispositivos móveis; navegação colapsável em ecrãs pequenos.
- Tabelas densas com alternativa de empilhamento ou scroll horizontal rotulado.
- Mapa e gráficos com toque e teclado; áreas de clique ≥ 40px.

### 6.3 Acessibilidade

- Contraste AA (§1.3); foco visível; navegação por teclado em mapa, filtros e gráficos.
- Gráficos com resumo textual/tabela acessível; `aria-label` em ícones.
- Sem conteúdo que pisque ou se mova sem controlo do utilizador.

### 6.4 Resiliência

- Falha de uma plataforma/endpoint afeta **apenas** o componente respetivo (Bloco 4, filtros), nunca a página inteira.
- Cache tolerante a falhas; conteúdo institucional (hero, metodologia) renderiza mesmo sem API.

### 6.5 Nenhum login no portal público

- Sem botões de "entrar/registar" no portal público; sem muros de conteúdo.

---

## 7. Dados fictícios / demonstrativos

1. Componentes ilustrativos (ex.: Bloco 5 inicial) exibem `DemoBanner` permanente: **"Dados fictícios apenas para ilustrar o componente."**
2. Série fictícia é visualmente distinta (ex.: padrão tracejado + `--aei-demo`) e **nunca** coexiste no mesmo eixo com série real sem separação explícita.
3. Ao substituir por dados reais, remover o banner e registar em `CHANGELOG.md`.
4. Qualquer número publicado sem fonte identificável é considerado defeito bloqueante.

---

## 8. Critérios de aceite da direção

- [ ] Homepage com os blocos 1–6 navegáveis e sem login.
- [ ] Camada clara e camada escura aplicadas conforme §1.1.
- [ ] Tokens de cor centralizados; nenhum valor hex hardcoded em componentes antes da aprovação (§9).
- [ ] Todo componente de dados implementa os 5 estados da §6.1.
- [ ] Todo dado exibe fonte, período e data de atualização.
- [ ] Dados fictícios marcados conforme §7.
- [ ] Mapa navega por teclado e respeita divisões por vigência.
- [ ] Responsivo em mobile; contraste AA verificado.
- [ ] Falha de uma plataforma não afeta as restantes.
- [ ] Nenhuma rota criada fora de `FUNCTIONAL_SPECIFICATION.md` §3.1.
- [ ] Build + lint do frontend passam (`npm run build`, `npm run lint`).

---

## 9. Decisões pendentes (aprovación humana antes da implementação)

| ID | Decisão | Proposta | Estado |
|---|---|---|---|
| P1 | Valores hex da paleta (§1.3) | tabela da §1.3 | ✅ **aprovado 2026-12-20** — valores aplicados em `apps/frontend/aei-web/src/theme.ts` (tokens `C`/`L`) |
| P2 | Tokens derivados (superfícies, texto, estados) | definir junto com P1 | ✅ derivados definidos no `theme.ts` com contraste AA verificado |
| P3 | Tipografia (família, pesos) | §1.4 | ⏳ Inter mantida em uso; aprovação formal pendente |
| P4 | Rota/área de **Redes sociais** | usar `/2027/sinais` ou criar rota nova | ⏳ **decisão arquitetural** — agente não decide (nav usa `/2027/sinais` como aproximação) |
| P5 | Biblioteca de gráficos e mapa (GeoJSON oficial vs. asset Wikimedia) | preferir fonte catalogada em `GEOGRAPHY_STRATEGY.md`; verificar licença de assets externos | ⏳ aguarda aprovação — Bloco 3 exibe estado "em preparação" até decisão |
| P6 | Rótulo de navegação "Províncias" vs. "Território" | proposta do utilizador: "Províncias" | ✅ aplicado na navegação (2026-12-20) |

---

**AEI — Direção visual do portal público.** Institucional claro para confiança; painel escuro para o dado. Com fonte, com estado honesto, sem login.
