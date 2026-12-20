# AEI — Guia Completo do Produto

> Para qualquer pessoa: o que é o AEI, que problema resolve, como resolve, como a IA e as redes sociais ajudam a informar e prever, quais são os objetivos, como usar na prática e que metodologias seguimos.

## 1. O problema

Em Angola, três coisas acontecem ao mesmo tempo — e nenhuma é fácil de acompanhar:

**a) A política mudou de espaço.** A conversa eleitoral já não está só nos comícios e jornais — está no Facebook, TikTok, YouTube e X. São milhões de publicações, comentários e reações por dia. Ninguém — nem jornalistas, nem partidos, nem cidadãos — consegue ler esse volume, medir o que importa ou comparar com o que dizia há um mês.

**b) Os dados oficiais estão dispersos e trancados.** Resultados eleitorais de 1992 a 2022 existem, mas espalhados por PDFs, portais e arquivos. Não há uma forma simples de perguntar "como votou o Huambo em 2012?" ou "como evoluiu o MPLA no Leste?".

**c) As previsões são suspeitas.** Quando alguém prevê resultados, normalmente é achismo, propaganda ou uma sondagem sem metodologia. Não existe um lugar público onde as previsões sejam feitas com método, mostrem a sua incerteza e publiquem publicamente os seus acertos e falhas.

**O resultado:** os angolanos decidem o seu futuro em 2027 sem ter acesso a informação organizada, mensurável e honesta.

## 2. Como o AEI resolve

O AEI é uma **plataforma pública de inteligência eleitoral** que faz três coisas ao mesmo tempo:

```mermaid
flowchart LR
    subgraph ENTRADA
        A[Redes sociais<br/>FB · TikTok · YouTube · X]
        B[Fontes oficiais<br/>CNE · Diário da República · parlamento]
        C[Imprensa e documentos<br/>programas · declarações · arquivos]
    end

    subgraph AEI_CORE["O que o AEI faz"]
        D[1 · COLETA<br/>conectores oficiais + agendamento]
        E[2 · ANÁLISE IA<br/>sentimento · entidades · temas · território]
        F[3 · AGREGação<br/>atenção por entidade/região/período]
        G[4 · PREDIÇÃO<br/>modelo calibrado + incerteza]
    end

    subgraph SAIDA["O que qualquer pessoa recebe"]
        H[Portal público<br/>resultados · história · sinais · previsões]
        I[Research Desk<br/>perguntas com citações reais]
        J[Administração<br/>gestão de dados e fontes]
    end

    A & B & C --> D --> E --> F --> G --> H
    F --> I
    J --> H
```

**Na prática:**

- Um cidadão abre `/2027` e vê a fase atual do ciclo, os candidatos confirmados e os marcos oficiais — sem precisar de conta.
- Um jornalista pergunta ao Research Desk "o que disseram os candidatos sobre habitação em Benguela?" e recebe resposta **só com registos que existem**, cada um com citação clicável.
- Um analista compara a atenção digital de dois candidatos por província e vê que a discussão no Huíla é diferente da de Luanda — com o nível de confiança declarado.
- Qualquer pessoa vê uma previsão de cenários para 2027 **com intervalo de incerteza, premissas e o histórico de acertos/falhas do modelo**.

## 3. Como a IA e as redes sociais ajudam a informar e prever

### 3.1 O papel das redes sociais

As redes são a **fonte primária de sinais** do AEI — porque é onde a política angolana acontece hoje. Mas o AEI não "lê redes" de forma ingénua:

- **Coleta autorizada** — apenas APIs oficiais e conteúdo público, dentro dos termos de cada plataforma. Sem contornar limites, sem conteúdo privado.
- **Normalização** — cada publicação de Facebook, TikTok, YouTube e X é convertida num modelo comum (`SocialContent`) com plataforma, autor, data, texto, métricas de engajamento e hash de deduplicação.
- **Classificação por IA** — cada publicação é analisada: que entidades menciona (candidato, partido, tema), qual o sentimento, que tópicos cobre, e — só quando há evidência — que território.
- **Agregação honesta** — o resultado não é "o candidato X está ganhando", é um **índice de atenção digital**: quantas publicações, que engajamento, que sentimento, onde.

### 3.2 O papel da IA

A IA no AEI tem três funções distintas, todas auditáveis:

| Função | O que faz | Limite declarado |
|---|---|---|
| **Análise de conteúdo** | Sentimento, entidades, temas, posicionamento por publicação | Score de confiança por análise; `model_version` registada |
| **Pesquisa (RAG)** | Responde perguntas só com registos existentes, com citações | Nunca inventa fontes; citações obrigatórias |
| **Predição** | Converte atenção+dados históricos em estimativas com incerteza | Nunca é intenção de voto; backtesting público |

**Regra fundamental:** a IA **analisa e organiza**, nunca **decide ou inventa**. Se o modelo não tem dados suficientes, o sistema diz "dados insuficientes" — não produz um número falso.

### 3.3 Como a previsão funciona (sem magia)

```mermaid
flowchart LR
    S[Sinais coletados<br/>atenção digital] --> I[Índice de atenção<br/>por entidade × território × tempo]
    H[Resultados oficiais<br/>1992–2022] --> C[Calibração]
    P[Pesquisas públicas<br/>com metodologia] --> C
    I --> C
    C --> M[Modelo estatístico<br/>regressão + ML]
    M --> BT[Backtesting<br/>prever o passado, medir erro]
    BT --> E[Estimativas 2027<br/>valor + intervalo + cenários]
    E --> PUB[Publicação<br/>com incerteza + track record]
```

A previsão **não é** "a IA adivinhou". É um modelo estatístico **calibrado com resultados eleitorais reais**, **validado por backtesting** (testado contra eleições passadas cujos resultados conhecemos) e **publicado com a sua margem de erro**. Quando a relação entre atenção digital e voto se provar fraca nos dados, o modelo reporta isso — não esconde.

## 4. Objetivos

### Objetivo geral

Ser a **referência pública de inteligência eleitoral de Angola** — a plataforma onde qualquer pessoa encontra dados oficiais organizados, sinais públicos medidos e estimativas honestas sobre 2027, com metodologia publicada e acessível sem barreiras.

### Objetivos específicos

1. **Organizar o conhecimento eleitoral** — história 1992–2022, partidos, candidatos e resultados num só lugar pesquisável.
2. **Medir a atenção pública** — sinais das redes por plataforma, território e entidade, com metodologia explícita.
3. **Prever com honestidade** — estimativas de cenários para 2027 com incerteza, calibradas com dados históricos e validadas por backtesting.
4. **Garantir rastreabilidade** — toda afirmação com fonte; toda previsão com metodologia e track record.
5. **Ser aberto** — portal público sem login; Research Desk sem cadastro; administração só por convite.

## 5. Como usar na prática (demonstração)

### Como cidadão

1. Entra em `aei.ao` (ou `/2027`) — vê a fase atual do ciclo, candidatos confirmados, próximos marcos oficiais.
2. Navega por `/resultados` — escolhe 2022 → Luanda → compara partidos com fonte em cada número.
3. Abre `/2027/sinais` — vê o que as redes dizem sobre os candidatos, por plataforma e província.
4. Abre `/2027/previsoes` — lê as estimativas de cenários **com intervalos de incerteza** e o histórico de acertos do modelo.

### Como jornalista/investigador

1. Usa o **Research Desk** (`/research`) — pergunta em linguagem natural; recebe resposta com citações clicáveis para documentos e registos reais.
2. Exporta/consulta dados territoriais por província — sempre com `SourceReference` e estado de validação.
3. Cita o AEI como fonte de **dados agregados**, nunca como autoridade política — cada número liga à fonte primária.

### Como analista/estudante

1. Consulta o modelo de dados e a metodologia em `docs/` — tudo público.
2. Verifica os backtests do modelo preditivo — erros de previsão por ciclo são públicos.
3. Reproduz análises: os dados de origem têm proveniência completa.

### Como campanha/partido

1. Regista as suas páginas/canais oficiais no catálogo de monitorização (via administração).
2. Acompanha a sua **atenção digital medida** — mesmas métricas para todos os atores, sem vantagem.
3. Nunca vê dados privados nem conteúdo restrito — só o que é público e permitido.

## 6. Metodologias de referência

O AEI não inventa métodos — adapta metodologias estabelecidas, declarando as suas limitações:

| Área | Metodologia de referência | Como aplicamos |
|---|---|---|
| **Análise de sentimento** | Análise de opinião computacional (Pang & Lee) | Classificação por publicação com score de confiança |
| **Extração de entidades** | NER + desambiguação (Manning, Jurafsky) | Ligação publicação→candidato/partido/tema via IA |
| **Índice de atenção** | Volume + engagement + sentimento (adaptado de social listening) | `AttentionMetric` por entidade×território×janela |
| **Previsão eleitoral** | Modelos de previsão baseados em sinais + calibração histórica | Regressão/ML calibrado com resultados 1992–2022 |
| **Validação preditiva** | Backtesting / walk-forward | `BacktestResult` — prever o passado, medir MAE/RMSE |
| **Incerteza** | Intervalos de confiança/previsão (conformal prediction quando aplicável) | `PredictionEstimate.lower/upper_bound` sempre visíveis |
| **Pesquisa por IA** | RAG (Lewis et al., 2020) | Respostas só com registos existentes + citações |
| **Proveniência de dados** | Data lineage / W3C PROV | `SourceClaim` + `SourceReference` em cada registo |
| **Geografia histórica** | Versionamento territorial (bitemporal) | `TerritoryVersion` — divisão vigente na data do dado |

**Declaração honesta:** o AEI é um projeto cívico-tecnológico, não um instituto de sondagens. As "previsões" são **estimativas estatísticas de sinais públicos**, não sondagens probabilísticas com amostragem — essa distinção é sempre comunicada.

## 7. Aspectos de análise que o AEI cobre

| Aspecto | O que medimos | Ferramenta |
|---|---|---|
| **Temporal** | Evolução da atenção/sentimento ao longo do ciclo | `AttentionMetric` por janela |
| **Territorial** | Diferenças entre as 21 províncias | `TerritoryVersion` + PostGIS |
| **Entidades** | Candidatos, partidos, coligações, temas | `PublicationEntityLink` + `ContentAnalysis` |
| **Plataformas** | Facebook vs. TikTok vs. YouTube vs. X | `SocialPlatform` separado |
| **Comparativo** | AEI vs. AEI entre ciclos/territórios | Resultados oficiais + sinais |
| **Incerteza** | Confiança de cada estimativa | Intervalos + `UncertaintyNote` |
| **Qualidade** | Taxa de erro do modelo | `BacktestResult` público |

## 8. Limitações que assumimos publicamente

- **Cobertura de APIs** — nem toda plataforma dá acesso igual; o que não é coletável é declarado.
- **Viés digital** — quem usa redes não é o eleitorado inteiro; o AEI mede *atenção*, não *voto*.
- **Bots e astroturfing** — podem distorcer sinais; deteção é fase posterior, declarada.
- **Primeiras previsões** — sem arquivo histórico de redes, as primeiras estimativas terão incerteza alta — dito na cara.
- **Dependência de aprovações** — Facebook/Meta, X, YouTube e TikTok exigem credenciais e aprovações externas (bloqueio B6 documentado).

## 9. Transparência — como verificar tudo

Cada pilar da transparência do AEI está documentado em [docs/governance/TRANSPARENCY.md](../governance/TRANSPARENCY.md): fonte em cada afirmação, metodologia publicada, track record público de previsões, incerteza sempre visível, separação de categorias, auditoria imutável e neutralidade.

## 10. Para técnicos

Toda a metodologia, arquitetura, modelo de dados e decisões estão documentadas:

- Produto: `docs/product/` (specs, visão, escopo, acesso)
- Dados: `docs/data/` (modelo, dicionário, inventário de tabelas, ingestão)
- Arquitetura: `docs/architecture/` (plataforma, eventos, IA, mensageria)
- Diagramas: `docs/diagrams/` (DER por domínio, fluxos, sequências)
- Decisões: `docs/adr/` (10 ADRs)
- Estado real: `PROJECT_STATUS.md`
