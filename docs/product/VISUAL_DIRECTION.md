# AEI — Direção Visual e Funcional do Portal Público

> **Tipo:** documento de direção (design + experiência) para orientar a implementação do portal público.
> **Versão:** 0.2 — **aplicada na prática** (home + 19 páginas interiores, 2026-12-27); §9 mantém os itens pendentes de decisão humana.
> **Estado da implementação:** sistema editorial entregue em duas rondas — tokens/camada editorial (`.aei-*` em `index.css`), home (Hero/Kpis/IntelPanels/ShowcaseRows) e varrimento completo das rotas públicas (painéis, tabelas, chips, takeaways derivados de dados, cabeçalho/rodapé institucionais). QA portal 36/36 · build+lint ✓. Referência de craft: data journalism (SPIEGEL takeaway por card, FT Visual Vocabulary título=mensagem, Colour=Signal cor só para dado/estado).
> **Data:** 2026-12-20 (direção) · 2026-12-27 (implementação).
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

### 1.1 Princípio — estilo UniFi dark (decisão 2026-12-20)

> **Decisão do utilizador (2026-12-20):** o portal usa o **estilo UniFi dark** — tema escuro único, acento dourado — em vez da proposta híbrida clara+escura anterior. A hierarquia institucional vs. analítica passa a ser feita por **superfície elevada, tipografia e estrutura**, não por fundo claro.

| Camada | Onde aparece | Aparência | Função |
|---|---|---|---|
| **Institucional** | Cabeçalho, hero, texto corrido, metodologia, sobre, documentos | Fundo UniFi `#07090d`, texto claro, muito espaço | Confiança, leitura longa, credibilidade |
| **Analítica (painéis elevados)** | KPIs, dashboards, mapas, gráficos, tabelas de resultado | Superfície elevada `#0d1017`, borda subtil, dados em cor saturada | Foco nos dados, contraste de séries, leitura de instrumento |

Regra: **o dado vive em painéis elevados; a explicação vive na página.** Todo gráfico/tabela tem, no mesmo bloco, fonte, período e limitações.

### 1.2 Tom e posicionamento

- O AEI assemelha-se a uma **plataforma profissional de inteligência de dados / observatório eleitoral moderno**.
- **Não é** um portal de notícias (sem manchetes, sem "última hora", sem feed cronológico como estrutura principal).
- **Não é** um site de campanha (sem cores partidárias, sem tom promocional, sem linguagem de mobilização).
- Voz: neutra, precisa, declarativa. Frases curtas. Sem superlativos. Incerteza dita em vez de escondida.

### 1.3 Paleta — UniFi dark (aprovada, §9 P1/P7)

Valores aprovados e implementados em `apps/frontend/aei-web/src/theme.ts` (tokens `C`/`L`) e sobrescritos no tema PrimeReact via `src/index.css`.

| Token | Nome | Valor | Uso | Estado |
|---|---|---|---|---|
| `--aei-bg` | Fundo UniFi | `#07090d` | Fundo de página | ✅ aprovado |
| `--aei-surface` | Superfície elevada | `#0d1017` | Painéis de dado, cartões | ✅ aprovado |
| `--aei-text` | Texto principal | `#eef1f5` | Texto sobre escuro | ✅ aprovado |
| `--aei-gold` | Dourado UniFi (acento) | `#e8b93e` | Logo, navegação ativa, CTA, destaques — **nunca** cor de série de dados | ✅ aprovado |
| `--aei-green` | Verde de dados | `#3fb950` | Série principal, estados positivos | ✅ aprovado |
| `--aei-blue` | Azul de dados | `#58a6ff` | Série secundária, links de dado | ✅ aprovado |
| `--aei-violet` | Violeta (só decoração) | `#a371f7` | Ícone circular do KPI "Províncias" — nunca cor de série | ✅ aplicado 2026-12-20 |
| `--aei-orange` | Laranja (só decoração) | `#f0883e` | Ícone circular do KPI "Conteúdos" — nunca cor de série | ✅ aplicado 2026-12-20 |
| `--aei-red` | Erro | `#f47067` | Estados de falha | ✅ aprovado |
| `--aei-muted` / `--aei-faint` | Texto secundário | `#8b93a1` / `#6b7280` | Metadados, fontes | ✅ aprovado |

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

### 1.4 Tipografia — ✅ aprovada (P3, 2026-12-20)

- Interface e texto: **Inter Variable** (auto-hospedada via `@fontsource-variable/inter`, sem pedidos externos), stack `'Inter Variable', 'Inter', system-ui, -apple-system, sans-serif`.
- Pesos: eixo variável 100–900 (400 corpo, 600 títulos/micro, 650–750 destaques inline).
- Números em tabelas e KPIs: **tabular nums** (algarismos alinhados).
- Títulos de painel analítico: caixa normal, peso 600; evitar caixa alta em massa.
- Corpo: 16px base (default do browser); mínimo 14px em tabelas densas. Medida de leitura ≤ 75 caracteres nas áreas institucionais.

### 1.5 Superfícies e elevação

- Página: fundo `#07090d` com brilho dourado subtil no canto superior direito (gradiente radial).
- Painel/cartão de dado: superfície `#0d1017`, borda 1px `rgba(255,255,255,0.09)`, raio 12–14px, sem sombra forte — separação por contraste e borda.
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

### 1.7 Stack de interface (decisão 2026-12-20)

| Biblioteca | Papel | Regra de uso |
|---|---|---|
| **PrimeReact 10** (`primereact`) | Componentes: `Button`, `Card`, `Chip`, `Tag`, `Skeleton`, `Chart`, `DataTable` (quando aplicável) | Usar componentes em vez de botões/chips/cartões ad-hoc; tema `lara-dark-blue` com variáveis sobrescritas para UniFi em `src/index.css` |
| **PrimeFlex** (`primeflex`) | Layout: `grid`/`col-*`, `flex`, `align-items-*`, `gap-*`, `mb-*` | Layout em classes, não em `display` inline |
| **PrimeIcons** (`primeicons`) | Ícones (`pi pi-*`) | Ícones em navegação, cartões de plataforma, KPIs e estados |
| **PrimeReact `Chart` + chart.js** | Gráficos | Séries em verde `#3fb950` / azul `#58a6ff`; dourado **nunca** como cor de série; grid e legendas em cinza de texto |

Versões registadas em `apps/frontend/aei-web/package.json`.

---

## 2. Estrutura da página inicial (`/`)

A página inicial é uma experiência completa em blocos. **Nenhum visitante precisa de conta, login ou cadastro.** Todos os blocos são navegáveis até as respetivas áreas.

### 2.0 Cabeçalho e rodapé

- **Cabeçalho (entregue):** marca `AEI` + descritor "Angola Election Intelligence — Observatório de dados e inteligência eleitoral de Angola" · navegação pública (colapsável em ≤960px, alvos ≥44px, fecha ao navegar) · **busca global** (`BuscaGlobal`, atalho Ctrl+K, índice de páginas/ciclos/províncias/partidos/candidatos, foco devolvido ao gatilho ao fechar) · **toggle claro/escuro** (localStorage `aei-theme`; `?theme=light|dark` também funciona) · skip-link `Saltar para o conteúdo` → `#conteudo`. Fora do cabeçalho: `main` recebe `tabIndex={-1}` como alvo do skip-link.
- **Navegação entregue (9 itens, rótulos + rotas oficiais):**

| Rótulo | Rota | Ícone | Estado |
|---|---|---|---|
| Início | `/` | `pi-home` | oficial |
| Eleições | `/eleicoes` | `pi-calendar` | oficial |
| Províncias | `/geografia` | `pi-map` | oficial (rótulo P6) |
| Redes sociais | `/2027/sinais` | `pi-globe` | ✅ oficial — rótulo P4 aprovado, título da página coerente |
| Análises | `/indicadores` | `pi-chart-bar` | oficial (rótulo proposto) |
| Pesquisa | `/research` | `pi-search` | oficial |
| Previsões | `/previsoes` | `pi-chart-line` | oficial |
| Relatórios | `/documentos` | `pi-file` | oficial |
| Sobre | `/sobre` | `pi-info-circle` | oficial |

- **Rodapé:** linha de links (Sobre, Metodologia, Fontes, Documentos, Research Desk, História, Resultados, Pesquisas, Previsões, Ciclo 2027) · texto institucional com aviso "atenção ≠ intenção de voto" · linha final com data de atualização + **indicador ao vivo** do `/api/status` ("● Sistema operacional" / "Sistema em manutenção").

### Bloco de abertura (hero)

- Título: **"Angola sob uma nova perspectiva de dados."**
- Apoio: "Explore a história eleitoral, acompanhe informações públicas e consulte análises sobre o ambiente político-eleitoral angolano."
- **Pesquisa pública** (client-side): províncias, anos e páginas do portal.
- Indicadores de contexto: **Dados históricos** · **21 províncias** · **Pesquisa pública**.
- Selo `AEI` com a assinatura "SABER · MEDIR · PREVER".

### Bloco 1 — Indicadores nacionais (KPIs)

Quatro cartões com **ícone circular colorido** (azul `--aei-blue`, violeta `--aei-violet`, verde `--aei-green`, laranja `--aei-orange` — cores de ícone, nunca séries de dados):

| Cartão | Fonte | Período/documento |
|---|---|---|
| Eleições | `/api/elections` | 1992–2022 |
| Províncias | `/api/provinces` | Lei n.º 14/24 |
| Fontes | catálogo | — · "Sem dados carregados" |
| Conteúdos | pipeline | publicações processadas |

Cada cartão: valor grande, nota de1 linha e linha compacta `Fonte · data` (ex.: `API AEI · 20/12/2026`). Sem dado → `—` + "Sem dados carregados". **Nunca** fabricar números.

### Linha de painéis analíticos (grelha 5/4/3)

1. **Histórico eleitoral** (col-5): barras 1.º/2.º lugar (% dos votos nacionais), anos `1992·2008·2012·2017·2022` como chips (1992–2017 sem rows na API → nota honesta "sem dados"), rótulo de valor sobre cada barra.
2. **Inteligência territorial** (col-4): **mapa real P5 entregue** (componente partilhado `MapaAngola`, geoBoundaries ADM1 2021, 18 polígonos, variante compacta) — clicar numa região navega para `/geografia` com seleção prévia + botão "Abrir mapa completo" + ranking **Vencedor por província (%)** a partir de `/api/elections/2022/results`.
3. **Redes sociais** (col-3): tabs de plataforma (Geral/Facebook/TikTok/X/YouTube), métricas empilhadas (publicações, interações, entidades) e gráfico de entidades — `/api/social-platforms` + `/api/signals/attention`.

### Linha de ciclos e síntese

- **Eleições por ano**: cartões por ciclo (2027 "Sem resultados" honesto, 2022 com detalhe, 2017/2012 com "Sem dados carregados").
- **Partidos e candidatos**: barras nacionais 2022 (MPLA/UNITA/PRS/FNLA) + top-3 candidatos com % e partido.
- **Análises e insights**: contagem de análises (`/api/pipeline/status`) + 3 bullets de capacidade.

### Linha previsões, atualidade e pesquisa

- **Previsões · cenários**: donut de cenários (`/api/predictions/latest`) com versão do modelo no centro, legenda com probabilidades, intervalo do líder e nota "atenção ≠ voto".
- **Notícias e comunicados**: estado vazio honesto ("Sem dados carregados") com ligações a Documentos e Sinais.
- **AI Research Desk**: cartão de destaque com CTA para `/research` e nota "Citação obrigatória · verifique sempre a fonte".

---

## 3. Mapa completo das páginas

Áreas e páginas do portal público. **Rotas oficiais** conforme `FUNCTIONAL_SPECIFICATION.md` §3.1. Rótulos de navegação são proposta de apresentação; rotas não são alteradas por este documento.

| Área | Páginas e funcionalidades | Rotas oficiais | Estado |
|---|---|---|---|
| **Início** | Visão nacional e destaques (§2) | `/` | ✅ entregue (2026-12-20/22) |
| **Eleições** | Histórico, resultados, partidos e candidatos | `/eleicoes`, `/eleicoes/:id`, `/resultados`, `/historia`, `/acontecimentos`, `/acontecimentos/:id` | ✅ entregue — detalhe de acontecimento com estado honesto até ingestão |
| **Território** | Angola, 21 províncias e análises territoriais | `/geografia` | ✅ entregue (P5) — mapa navegável por teclado, painel por região, tabela alternativa |
| **Redes sociais** | Facebook, TikTok, YouTube e X — publicações, assuntos, métricas | `/2027/sinais` | ✅ P4 resolvido — rota oficial mantida (§9) |
| **Candidatos** | Perfis, histórico e informações documentadas | `/candidatos`, `/candidatos/:slug` | ✅ entregue — detalhe com desempenho provincial 2022 |
| **Partidos** | Histórico, candidaturas e resultados | `/partidos`, `/partidos/:slug` | ✅ entregue — detalhe com estatísticas e tabela provincial |
| **Inteligência** | Temas, tendências e indicadores | `/indicadores`, `/pesquisas` | ✅ entregue — indicadores servidos por `/api/catalog/indicators` (fonte·período por linha) |
| **Pesquisa** | AI Research Desk público | `/research` | oficial |
| **Previsões** | Modelos, cenários, incerteza e validação | `/previsoes`, `/2027/previsoes` | oficial |
| **Relatórios** | Publicações, documentos, fontes, metodologia | `/documentos`, `/documentos/:id`, `/fontes`, `/metodologia` | ✅ entregue — catálogo via `/api/catalog/documents` (vazio = honesto) |
| **Sobre** | Objetivo, fontes, transparência e governança | `/sobre` | oficial |
| **Ciclo 2027** | Estado do ciclo, sinais, marcos | `/2027`, `/2027/sinais`, `/2027/previsoes` + extensões internas `/2027/{candidatos,partidos,territorios,resultados,propostas,declaracoes,cronologia}` | ✅ entregue — **nota:** as extensões `/2027/*` para além de §3.1 foram criadas em sessões anteriores; pendentes de ratificação em §3.1 ou remoção |

A administração (`/admin/*`) **não** faz parte do portal público: layout, navegação e autorização próprios (`FUNCTIONAL_SPECIFICATION.md` §3.3).

---

## 4. Comportamento funcional das principais telas

### 4.1 Mapa eleitoral (território)

> **Entregue (P5, 2026-12-22):** componente partilhado `src/components/MapaAngola.tsx` (geoBoundaries ADM1 2021, domínio público, 18 polígonos, cache de fetch) usado em `/geografia` e no painel da homepage. Seleção por clique e por teclado (Tab/Enter/Espaço), painel lateral com capital/INE/código/vencedor2022/atenção, tabela das 21 províncias como alternativa textual, nota da divisão da época (Lei n.º 14/24). Mapeamento `GEO_TO_API` centralizado em `src/geo.ts`.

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

> **Implementado (2026-12-21/22):** primitivas `src/components/ui/States.tsx` (`LoadingBlock`/`Skeleton`, `EmptyState`, `ErrorState`+retry, `PartialNotice`, `SourceChip`, `Panel`) + `PageShell` (`src/components/ui/PageShell.tsx`) + hook `useCatalog` (`src/useCatalog.ts`) para `/api/catalog/*`. Aplicado em todas as páginas com dados.

| Estado | Comportamento |
|---|---|
| `loading` | Skeleton estável (sem layout shift); sem números falsos |
| `ok` | Dado + `SourceChip` (fonte, período, atualização) |
| `empty` | "Sem dados para este território/período" / "Sem dados carregados" — **nunca** `0` implícito |
| `error` | Mensagem de falha + ação de tentar de novo; nunca apaga o resto da página |
| `partial` | Cobertura declarada: "dados disponíveis para X de Y" |

### 6.2 Responsividade

> **Implementado:** navegação colapsável com botão hambúrguer (`aria-expanded`/`aria-controls`, fecha ao navegar, alvos ≥44px ≤960px), tabelas densas em `.aei-table-scroll` (scroll horizontal com `role="region"` + `aria-label`), mapa e botões com áreas ≥40px e foco visível (`:focus-visible` outline sólido 2px).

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

- [x] Homepage com os blocos 1–6 navegáveis e sem login.
- [x] Camada clara e camada escura aplicadas conforme §1.1 (toggle + `?theme=`).
- [x] Tokens de cor centralizados; nenhum valor hex hardcoded em componentes antes da aprovação (§9).
- [x] Todo componente de dados implementa os 5 estados da §6.1 (`States.tsx` + `useCatalog`).
- [x] Todo dado exibe fonte, período e data de atualização (`SourceChip`, linhas `fonte · período` no catálogo de indicadores).
- [x] Dados fictícios marcados conforme §7 (nenhuma série fictícia em produção; `DemoBanner` sem uso).
- [x] Mapa navega por teclado e respeita divisões por vigência (P5).
- [x] Responsivo em mobile; contraste AA verificado (QA programático).
- [x] Falha de uma plataforma não afeta as restantes (estados por bloco/componente).
- [ ] Nenhuma rota criada fora de `FUNCTIONAL_SPECIFICATION.md` §3.1 — **pendente:** extensões `/2027/{candidatos,partidos,territorios,resultados,propostas,declaracoes,cronologia}` criadas em sessões anteriores, fora da lista da §3.1 (ver §3).
- [x] Build + lint do frontend passam (`npm run build`, `oxlint` 0 erros/0 avisos) · QA 27/27 verificações.

---

## 9. Decisões pendentes (aprovação humana antes da implementação)

| ID | Decisão | Proposta | Estado |
|---|---|---|---|
| P1 | Valores hex da paleta (§1.3) | tabela da §1.3 (UniFi dark) | ✅ **aprovado 2026-12-20** — aplicado em `apps/frontend/aei-web/src/theme.ts` (tokens `C`/`L`) + sobrescritos no tema PrimeReact (`src/index.css`) |
| P2 | Tokens derivados (superfícies, texto, estados) | definir junto com P1 | ✅ derivados definidos no `theme.ts` com contraste AA verificado |
| P3 | Tipografia (família, pesos) | §1.4 | ✅ **aprovado 2026-12-20** — Inter Variable auto-hospedada (`@fontsource-variable/inter`) + `tabular-nums` + pesos 600/650/700; verificado `document.fonts.check` |
| P4 | Rota/área de **Redes sociais** | usar `/2027/sinais` ou criar rota nova | ✅ **aprovado 2026-12-20** — mantida a rota oficial `/2027/sinais` (sem rotas fora de §3.1); título da página passou a "Redes sociais · sinais de atenção" para coerência com o rótulo do nav |
| P5 | Biblioteca de gráficos e mapa (GeoJSON oficial vs. asset Wikimedia) | preferir fonte catalogada em `GEOGRAPHY_STRATEGY.md`; verificar licença de assets externos | ✅ **entregue 2026-12-22** — `public/geo/ago-adm1.geojson` (geoBoundaries AGO ADM1 2021, Public Domain, 18 features) + componente `MapaAngola` (homepage + `/geografia`); mapeamento 18→21 (Lei n.º 14/24) e nota da divisão do período no UI |
| P6 | Rótulo de navegação "Províncias" vs. "Território" | proposta do utilizador: "Províncias" | ✅ aplicado na navegação (2026-12-20) |
| P7 | Estilo global e stack de interface | utilizador decidiu **estilo UniFi dark** (substitui o híbrido claro) + **PrimeReact / PrimeFlex / PrimeIcons / PrimeReact Chart** | ✅ **aprovado 2026-12-20** — implementado (§1.1, §1.3, §1.7) |

---

**AEI — Direção visual do portal público.** Estilo UniFi dark; dado em painéis elevados; componentes PrimeReact. Com fonte, com estado honesto, sem login.
