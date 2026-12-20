# AEI — Especificação Funcional: Módulo Eleições 2027

> **Central de Acompanhamento e Inteligência do Ciclo Eleitoral de 2027.**
> O primeiro produto do AEI: plataforma de acompanhamento, informação e **inteligência preditiva** preparada para as Eleições Gerais de Angola de 2027 — cobrindo coleta de sinais, análise por IA e estimativas de cenários, além do ciclo institucional completo.
> Estado: proposta de especificação — página a página. Última atualização: 2026-12-19 (v1.3 — direção preditiva).

## 1. Contexto e premissa temporal

A preparação eleitoral de 2027 **já está em andamento** (dados de dezembro de 2026):

- Atualização do registo eleitoral prevista até **31 de março de 2027**.
- CNE já divulgou etapas de preparação do material eleitoral e da solução tecnológica.
- Data da votação a definir por ato oficial de convocação; legislação prevê preferencialmente a **segunda quinzena de agosto**, a confirmar formalmente.

**Implicação:** o AEI deve estar operacional **antes** da campanha — começar com história, biografias, partidos, preparação, documentos e geografia; acrescentar votação/resultados à medida que as fontes oficiais publicam.

## 2. As quatro etapas do ciclo 2027

| Etapa | Conteúdo |
|---|---|
| **Pré-eleitoral** | Acompanhamento das instituições eleitorais; atualizações do processo; partidos, lideranças, candidatos; biografias e histórico; documentos e programas políticos; indicadores territoriais e histórico |
| **Período eleitoral** | Agenda e acontecimentos públicos; discursos, entrevistas, debates; propostas e programas; notícias e declarações; monitoramento de fontes autorizadas; comparação documental de propostas |
| **Dia da votação** | Informações oficiais do processo; participação e comunicados; resultados provisórios **identificados como provisórios**; atualizações por território quando publicadas; comunicados CNE e decisões judiciais |
| **Pós-eleitoral** | Resultados oficiais definitivos; distribuição territorial; comparação com eleições anteriores; contencioso; relatório histórico de 2027; arquivo de documentos, acontecimentos e dados |

## 3. Arquitetura de informação do módulo

### 3.1 Navegação principal do portal (foco 2027)

| Área | Funcionalidade |
|---|---|
| **Eleições 2027** | Central de acompanhamento do ciclo |
| **Candidatos** | Biografias, trajetórias, declarações |
| **Partidos** | História, programas, participação |
| **Propostas** | Consulta e comparação documental |
| **Territórios** | Províncias, municípios, indicadores |
| **Notícias e acontecimentos** | Cronologia de informações públicas |
| **Pesquisas e indicadores** | Dados com metodologia e origem |
| **Resultados** | Provisórios e definitivos (quando publicados) |
| **História eleitoral** | Contexto de 1992 a 2022 |
| **Previsões e sinais** | Estimativas de cenários, atenção pública por plataforma/região, incerteza |
| **Research Desk** | Pesquisa com IA e fontes verificáveis |

### 3.2 Perfil de candidato 2027

Biografia · partido · trajetória · **propostas publicadas** · **declarações** · participação eleitoral · fontes.

### 3.3 Perfil territorial 2027

Candidatos e partidos relacionados · informações eleitorais · acontecimentos locais · resultados históricos.

### 3.4 Estados de candidatura (regra crítica)

Não confundir — cada estado é classificação própria com fonte:

`anunciado pelo partido` → `pré-candidato` → `candidatura formalmente apresentada` → `candidatura definitivamente admitida` → `eleito/não eleito` (pós-votação)

## 4. Entidades de dados do módulo 2027

| Entidade | Função |
|---|---|
| `ElectionCycle` | Ciclo eleitoral de 2027 (fases, marcos oficiais) |
| `PoliticalParty` | Partidos e coligações |
| `Candidate` | Candidatos e pré-candidatos |
| `Candidacy` | Participação de cada pessoa na eleição, com estado |
| `PoliticalBiography` | Biografias e trajetórias |
| `ElectionProposal` | Propostas e programas documentados |
| `PoliticalEvent` | Acontecimentos do ciclo |
| `PublicStatement` | Declarações públicas (discursos, entrevistas, debates) |
| `GeographicUnit` | Províncias, municípios, comunas, localidades |
| `ElectoralResult` | Resultados e respetivas versões (provisório/definitivo) |
| `Source` | Origem e credibilidade documental |
| `SourceClaim` | Afirmações associadas às respetivas fontes |
| `ElectionTimeline` | Cronologia do processo eleitoral |
| `SocialPlatform` / `SocialPublication` | Plataformas e publicações coletadas (v1.3) |
| `PublicationEntityLink` / `ContentAnalysis` | Classificação IA: entidade, tema, sentimento (v1.3) |
| `AttentionMetric` | Agregados de atenção por entidade×território×período×plataforma (v1.3) |
| `PredictionModel` / `PredictionRun` / `PredictionEstimate` / `PredictionScenario` | Estimativas com incerteza (v1.3, ADR 0009) |
| `BacktestResult` / `PollingSurvey` | Validação contra oficiais e âncora de calibração (v1.3) |

**Toda informação regista:** origem, data de publicação, data de recolha, estado de verificação, histórico de alterações.

## 5. Páginas do módulo (catálogo)

| Página | Rota | Conteúdo |
|---|---|---|
| Central 2027 | `/2027` | Estado do ciclo, marcos oficiais, cobertura, acesso rápido |
| Cronologia | `/2027/cronologia` | ElectionTimeline: registo eleitoral, material, convocação, campanha, votação, resultados |
| Candidatos 2027 | `/2027/candidatos` | Lista por estado de candidatura, partido, província |
| Candidato | `/candidatos/:slug` | Perfil completo (ver §3.2) |
| Partidos 2027 | `/2027/partidos` | Participação no ciclo, programas, coligações |
| Propostas | `/2027/propostas` | Programas documentados, comparação por tema |
| Territórios | `/2027/territorios` | Painéis por província/município |
| Acontecimentos | `/acontecimentos` | Cronologia pública do ciclo |
| Declarações | `/2027/declaracoes` | Discursos, entrevistas, debates indexados por entidade |
| Resultados 2027 | `/2027/resultados` | Provisórios → definitivos, por território |
| Sinais e atenção | `/2027/sinais` | Menções, sentimento, alcance por plataforma/região/candidato |
| Previsões 2027 | `/2027/previsoes` | Estimativas de cenários com probabilidade e incerteza |
| Fontes | `/fontes` | CNE, partidos, media, documentos oficiais, plataformas |

## 6. Regras editoriais do módulo

1. **Mesmos critérios para todos** — todos os partidos, candidatos e concorrentes tratados com os mesmos critérios editoriais; sem favorecer nem prejudicar.
2. **Previsões com metodologia e incerteza** — o AEI produz estimativas de cenários (ADR 0009), sempre etiquetadas como estimativa do AEI — nunca como resultado oficial; resultados provisórios vêm das fontes oficiais e são identificados como tal.
3. **Menções ≠ intenção de voto** — atenção pública e sinais nunca são apresentados como votos; a conversão em estimativa exige modelo calibrado e documentado.
4. **Estados de candidatura explícitos** — cada registo mostra seu estado e fonte.
5. **Fonte obrigatória** — toda informação nova (declaração, proposta, acontecimento) tem `Source` + `SourceClaim`.
6. **Cobertura visível** — mostrar o que está coberto e o que ainda não tem dados.
7. **Resultados versionados** — `ElectoralResult` guarda versões (provisório, retificação, definitivo).

## 7. Prioridades de desenvolvimento

| Prioridade | Entrega |
|---|---|
| **P0** | Estrutura do ciclo eleitoral 2027 e fontes |
| **P0** | Cadastro de partidos e candidatos |
| **P0** | Biografias e histórico político |
| **P0** | Geografia eleitoral e painéis |
| **P0** | **Coleta de sinais públicos** (plataformas com API aprovada) |
| **P1** | Notícias, acontecimentos e declarações |
| **P1** | Programas e comparação documental |
| **P1** | Research Desk com IA |
| **P1** | **Estimativas preditivas v1** (atenção calibrada, com incerteza) |
| **P2** | Resultados em tempo real (se fontes oficiais disponíveis) |
| **P2** | Relatório histórico e análise pós-eleitoral |
| **P2** | Modelo estatístico completo (Camada 3) com dados suficientes |

## 8. Critérios de aceite do módulo (rascunho)

1. `/2027` mostra o estado do ciclo com marcos oficiais datados e fontes.
2. Um visitante identifica cada candidato com seu estado de candidatura e fonte.
3. Perfis de candidato ligam biografia, partido, propostas, declarações e trajetória.
4. Painéis territoriais mostram o que existe por província/município — com cobertura explícita.
5. Declarações e acontecimentos aparecem na cronologia com fonte.
6. Resultados (quando existirem) distinguem provisório de definitivo.
7. Nenhuma informação sem fonte; nenhum estado de candidatura presumido.
