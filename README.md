# AEI — Angola Election Intelligence

**Plataforma pública de inteligência eleitoral preditiva para o ciclo de 2027**

*Paulo Mário Valente Bumba — Angola — 2026*

---

## Resumo

Este artigo descreve o **AEI (Angola Election Intelligence)**, uma plataforma pública de inteligência eleitoral preditiva desenvolvida para o ciclo eleitoral angolano de 2027. O sistema integra três fontes de dados — sinais de redes sociais (Facebook, TikTok, YouTube, X), fontes oficiais (CNE, Diário da República) e arquivos documentais — num pipeline de coleta autorizada, normalização, análise por IA, agregação territorial e modelagem preditiva. São apresentados o problema que o sistema resolve, a fundamentação teórica das suas metodologias, os materiais e métodos adotados, os resultados de funcionamento previstos e as limitações assumidas publicamente. A proposta central do projeto é a **verificabilidade**: cada número com fonte, cada previsão com intervalo de incerteza e cada falha do modelo publicada.

**Palavras-chave:** inteligência eleitoral · análise preditiva · processamento de linguagem natural · proveniência de dados · transparência algorítmica · Angola.

## 1. Introdução

Em Angola, a política já não acontece apenas nos comícios — acontece no Facebook, no TikTok, no YouTube e no X. Milhões de publicações, comentários e reações por dia compõem uma conversa política que nenhum cidadão, jornalista ou instituição consegue ler, medir ou comparar. Simultaneamente, os resultados eleitorais de 1992 a 2022 permanecem dispersos em PDFs, portais e arquivos, e as previsões públicas são frequentemente suspeitas — ou achismo, ou propaganda.

O AEI propõe uma alternativa: uma plataforma pública que **recolhe com autorização, organiza com rigor, mede com IA auditável e prevê com honestidade**. Não se trata de um portal de notícias nem de um sistema de adivinhação — trata-se de um instrumento de inteligência eleitoral com metodologia publicada, acessível sem login a qualquer cidadão.

A **lacuna** que este trabalho preenche é tripla: (i) ausência de um repositório público, pesquisável e territorialmente integrado dos dados eleitorais angolanos; (ii) ausência de instrumentos que meçam a conversa política digital com metodologia explícita; e (iii) ausência de previsões públicas calibradas, com incerteza declarada e registo de acertos e falhas.

O **propósito** do AEI é ser a referência pública de inteligência eleitoral de Angola: o lugar onde qualquer pessoa encontra dados oficiais organizados, sinais públicos medidos e estimativas honestas sobre 2027 — com metodologia publicada e acessível sem barreiras.

## 2. Fundamentação teórica

O AEI não inventa métodos — adapta metodologias estabelecidas, declarando as suas limitações:

| Área | Referência | Aplicação no AEI |
|---|---|---|
| Análise de sentimento | Pang & Lee (2008) — opinion mining | Sentimento/posicionamento por publicação, com score de confiança |
| Extração de entidades | NER + desambiguação (Jurafsky & Martin) | Publicação → candidato/partido/tema via `PublicationEntityLink` |
| Índice de atenção | Social listening (volume + engagement + sentimento) | `AttentionMetric` por entidade × território × janela × plataforma |
| Previsão eleitoral | Modelos de sinais + calibração histórica | Regressão/ML calibrado com resultados 1992–2022 |
| Validação preditiva | Backtesting / walk-forward | `BacktestResult` — o modelo "prevê" o passado e mede o erro |
| Incerteza quantificada | Intervalos de confiança / conformal prediction | `lower_bound`/`upper_bound` sempre visíveis em cada estimativa |
| Pesquisa por IA | RAG — Lewis et al. (2020) | Respostas só com registos existentes + citações verificáveis |
| Proveniência de dados | W3C PROV / data lineage | `SourceClaim` + `SourceReference` em cada registo |
| Geografia histórica | Versionamento bitemporal | `TerritoryVersion` — divisão administrativa vigente na data do dado |

**Declaração metodológica:** o AEI é um projeto cívico-tecnológico, **não um instituto de sondagens**. As previsões produzidas são estimativas estatísticas de sinais públicos — não sondagens probabilísticas com amostragem. Esta distinção é comunicada em todos os pontos de contacto com o público.

## 3. Materiais e métodos

### 3.1 Materiais (fontes de dados)

- **Redes sociais**: Facebook, TikTok, YouTube e X — via APIs oficiais e conteúdo público, dentro dos termos de cada plataforma. Credenciais por ambiente, nunca no código.
- **Fontes oficiais**: CNE, Diário da República, parlamento e órgãos do Estado — com `SourceReference` por registo.
- **Arquivos documentais**: programas eleitorais, declarações, biografias e registos históricos.
- **Pesquisas públicas**: sondagens com metodologia e amostra declaradas (`PollingSurvey`) — âncora de calibração.

### 3.2 Métodos

**Coleta e normalização.** Conectores independentes por plataforma produzem `SocialContent` — modelo normalizado com plataforma, autor externo, data, texto, métricas de engajamento e `ContentHash` para deduplicação. A coleta é contínua, agendada fora da API HTTP, com rate limiting, retentativas, registo de execuções e métricas de sucesso/falha.

**Análise por IA.** Três funções distintas, auditáveis via `model_version`: (i) análise de conteúdo — sentimento, entidades, temas e evidência territorial por publicação; (ii) pesquisa RAG — respostas restritas a registos existentes com citações obrigatórias; (iii) predição — conversão de sinais em estimativas. Regra fundamental: a IA **analisa e organiza, nunca decide nem inventa** — dados insuficientes produzem a resposta "dados insuficientes".

**Modelagem preditiva.** Pipeline: sinais coletados → índice de atenção (entidade × território × janela × plataforma) → indicadores → modelo calibrado com resultados oficiais 1992–2022 e pesquisas públicas → estimativas com intervalo de incerteza e cenários → **backtesting obrigatório** (o modelo "prevê" eleições passadas e o erro é publicado).

**Proveniência e governança.** Toda afirmação liga-se a `Source`/`SourceClaim` com estado de verificação; categorias (resultado oficial, pesquisa, sinal social, análise IA, previsão) são estritamente separadas; administração só por convite com RBAC e `AuditLog` imutável; conteúdo publicado nunca é editado destrutivamente.

**Arquitetura técnica.** .NET 10 (API + MassTransit) · React + TypeScript · Python + FastAPI · Kafka (stream) + RabbitMQ (filas) · PostgreSQL + PostGIS + pgvector · Redis · MinIO · Ollama — ver Apêndice técnico.

## 4. Resultados

O AEI é um sistema em construção; os "resultados" deste artigo são as **capacidades implementadas e as saídas previstas**, não métricas de desempenho experimental.

### 4.1 Capacidades implementadas

- **Fundação técnica**: monorepo com Docker Compose, API .NET 10 com Kafka+RabbitMQ via MassTransit, frontend React e serviço Python — compilação verificada.
- **Modelo de dados**: ~62 tabelas previstas por domínio (identidade, eleitoral, fontes, geografia, sinais, predição, pesquisa, governança), das quais 19 já implementadas com índices de deduplicação.
- **Módulo de coleta social**: 4 coletores estruturados (Facebook, YouTube, X, TikTok) com normalização, catálogo de monitorização, eventos Kafka `aei.social.*.v1`, scheduler fora da API e deduplicação — testado (11 testes).
- **Endpoints públicos** de leitura de dados eleitorais (províncias, eleições, resultados, plataformas).

### 4.2 Saídas previstas do sistema

- Portal público `/2027` com fases do ciclo, candidatos e marcos oficiais.
- Sinais por plataforma/região/candidato com metodologia explícita.
- Previsões de cenários com intervalo de incerteza, premissas e track record.
- Research Desk com respostas citáveis apenas a registos existentes.

## 5. Discussão

### 5.1 O que o sistema mede — e o que não mede

| Mede | Não mede |
|---|---|
| Atenção digital (menções, engajamento, sentimento) | Intenção de voto |
| Distribuição territorial **com evidência** | Localização do autor pela localização da publicação |
| Resultados oficiais com fonte | "Verdade" política — apresenta fontes, não vereditos |
| Incerteza de cada estimativa | Certeza — toda previsão tem intervalo e histórico de erro |

### 5.2 Discussão metodológica

A questão central do AEI é: **até que ponto a atenção digital prediz o voto em Angola?** A resposta honesta é que ainda não se sabe — e é por isso que o modelo se calibra com resultados históricos e pesquisas, passa por backtesting obrigatório e publica os seus erros. Se a relação se provar fraca nos dados, o sistema reporta isso em vez de o esconder. Esta postura — medir a própria capacidade de previsão — distingue o AEI de um portal de opiniões.

### 5.3 Limitações

- **Viés digital** — quem usa redes não é o eleitorado inteiro.
- **Cobertura de APIs** — nem toda plataforma dá acesso igual; lacunas declaradas.
- **Bots e astroturfing** — podem distorcer sinais; deteção é fase posterior.
- **Primeiras previsões** — sem arquivo de redes de 2022, a incerteza inicial será alta e declarada.
- **Dependência de aprovações externas** — Meta, X, YouTube e TikTok exigem credenciais e aprovações.
- **Estado de implementação** — o sistema está em construção; capacidades de produto (portal, dashboards, Research Desk funcional, previsões reais) dependem das entregas restantes e de aprovações externas.

## 6. Conclusão

O AEI nasceu de uma constatação simples: **os angolanos merecem melhor informação para decidir o seu futuro.** A política de 2027 já está a acontecer nas redes, nos arquivos e nos resultados oficiais — mas dispersa, ruidosa e sem método.

Este projeto propõe a alternativa: uma plataforma pública que recolhe com autorização, organiza com rigor, mede com IA auditável e prevê com honestidade — sempre com fonte, sempre com incerteza, sempre aberta a todos.

O que o AEI **não** promete é certeza. O que promete é **verificabilidade**: cada número com fonte, cada previsão com margem de erro, cada falha do modelo publicada. Num ambiente onde a informação política é frequentemente opaca ou interessada, essa é a proposta de valor — e a razão de ser do projeto.

*Saber. Medir. Prever — com fonte, com incerteza, para todos.*

---

## Referências

- Lewis, P., et al. (2020). *Retrieval-Augmented Generation for Knowledge-Intensive NLP Tasks*. NeurIPS.
- Pang, B., & Lee, L. (2008). *Opinion Mining and Sentiment Analysis*. Foundations and Trends in Information Retrieval.
- Jurafsky, D., & Martin, J. H. *Speech and Language Processing* (cap. NER e desambiguação).
- W3C. *PROV-DM: The PROV Data Model*.
- APA. *Journal Article Reporting Standards* — estrutura IMRaD.
- Documentação interna: `docs/adr/` (10 ADRs), `docs/product/`, `docs/data/`, `docs/architecture/`, `docs/governance/TRANSPARENCY.md`.

---

# Apêndice técnico

A administração (com login, por convite) gere eleições, resultados, documentos, fontes, utilizadores e auditoria.

> **Fora do MVP:** cluster Kubernetes, processamento distribuído em múltiplas máquinas, pesquisas próprias com amostragem. A coleta de redes sociais, análise de sinais e **estimativas preditivas fazem parte do produto** — ver [docs/product/MVP_SCOPE.md](docs/product/MVP_SCOPE.md) e [ADR 0009](docs/adr/0009-modelo-preditivo.md).

**Regra metodológica:** menções, sentimento e intenção de voto não são a mesma coisa — estimativas são calibradas, apresentam incerteza e nunca se apresentam como resultado oficial. Resultados oficiais, pesquisas, observações sociais e análises de IA são categorias separadas — nunca misturadas.

> **Estado atual:** fundação técnica implementada (monorepo, Docker Compose, .NET 10, React, Python, Kafka+RabbitMQ via MassTransit) e modelo de dados da Entrega 2 escrito. Ver [PROJECT_STATUS.md](PROJECT_STATUS.md).

## Arquitetura geral

```mermaid
flowchart LR
    subgraph Fontes
        F1[Redes sociais<br/>FB · TikTok · YouTube · X]
        F2[Fontes oficiais<br/>CNE · Diário da República]
        F3[Imprensa e documentos]
    end

    subgraph AEI
        C[Coleta e validação] --> K{{Kafka<br/>eventos}}
        K --> W[Workers<br/>entidades · sentimento · temas · território]
        W --> IA[IA · Ollama] --> DB[(PostgreSQL<br/>PostGIS + pgvector)]
        DB --> P[Motor preditivo<br/>atenção → cenários + incerteza]
    end

    subgraph Produto
        PR[Portal público<br/>/2027 · /resultados · /previsoes]
        RD[Research Desk]
        AD[Administração]
    end

    F1 & F2 & F3 --> C
    P --> PR
    DB --> PR & RD
    AD --> DB
```

Arquitetura **dirigida a eventos e distribuída**: API .NET 10 + serviço Python de IA + frontend React, PostgreSQL como fonte durável, **Kafka para streaming de eventos** e **RabbitMQ para filas de tarefas — ambos via MassTransit**. Clean Architecture + DDD + CQRS — ver [docs/architecture/PLATFORM_ARCHITECTURE.md](docs/architecture/PLATFORM_ARCHITECTURE.md), [docs/architecture/EVENT_DRIVEN_ARCHITECTURE.md](docs/architecture/EVENT_DRIVEN_ARCHITECTURE.md) e [docs/architecture/DDD_CQRS_CLEAN.md](docs/architecture/DDD_CQRS_CLEAN.md).

## Stack tecnológica

| Camada | Tecnologia | Função |
|---|---|---|
| Backend | .NET (ASP.NET Core) | API REST, casos de uso, auth admin, auditoria |
| Frontend | React + TypeScript + Vite | Portal público, `/research`, `/admin` |
| IA/ML | Python + FastAPI | RAG, embeddings, processamento documental |
| LLM local | Ollama | Modelos locais para respostas e embeddings |
| Dados | PostgreSQL (+ PostGIS + pgvector) | Persistência, geo histórica, vetores; MinIO para documentos |
| Cache | Redis | Cache-aside, locks, estado temporário — nunca persistência crítica |
| Mensageria | RabbitMQ + MassTransit | Filas de tarefas (workers) |
| Streaming | Kafka + MassTransit Rider | Stream de eventos de ingestão e pipeline |
| Infra | Docker / Docker Compose | Ambiente local reproduzível |
| Observabilidade | OpenTelemetry · Prometheus · Grafana | Logs, métricas, tracing |

> Kubernetes e clustering multi-máquina ficam para fases posteriores — ver [docs/architecture/DEPLOYMENT_ARCHITECTURE.md](docs/architecture/DEPLOYMENT_ARCHITECTURE.md) e [ADR 0008](docs/adr/0008-kubernetes.md).

## Estrutura do repositório (atual + alvo)

```
AEI/
├── README.md · PROJECT_STATUS.md · CHANGELOG.md · AEI.md
├── docs/
│   ├── product/           # visão, specs funcionais, escopo MVP, acesso, testes
│   ├── architecture/      # OVERVIEW, PLATFORM_ARCHITECTURE, DDD_CQRS_CLEAN,
│   │                      # USE_CASES, ERD, DISTRIBUTED_ARCHITECTURE
│   ├── data/              # DOMAIN_MODEL (oficial), DATA_DICTIONARY,
│   │                      # GEOGRAPHY_STRATEGY
│   ├── governance/        # DATA_GOVERNANCE (proveniência/validação)
│   ├── api/               # API_CONTRACTS (conceitual)
│   ├── adr/               # 10 ADRs reconciliados
│   ├── roadmap/           # ROADMAP por fases
│   ├── project-progress/  # registos datados
│   └── auditoria/         # auditoria completa do projeto
├── apps/
│   ├── backend/           # .NET 10: AEI.Api (API + MassTransit + EF Core)
│   ├── frontend/aei-web/  # React + TS + Vite
│   └── ai/                # Python + FastAPI + aei_collectors
├── building-blocks/contracts/  # eventos versionados (JSON Schema + exemplos)
├── infrastructure/        # postgres/init (PostGIS+pgvector), configs
├── docker-compose.yml     # postgres, kafka, rabbitmq, redis, minio, ollama
└── docs/diagrams/         # diagramas Mermaid (.mmd) — fonte canónica
```

## Documentos-chave

| Documento | Conteúdo |
|---|---|
| [docs/product/FUNCTIONAL_SPECIFICATION.md](docs/product/FUNCTIONAL_SPECIFICATION.md) | Spec funcional **v1.3** — fonte de verdade do produto |
| [docs/product/SOCIAL_COLLECTION_SPEC.md](docs/product/SOCIAL_COLLECTION_SPEC.md) | Spec de coleta e sinais (Entrega 7) |
| [docs/product/PREDICTION_SPEC.md](docs/product/PREDICTION_SPEC.md) | Spec de previsões (Entrega 8) |
| [docs/data/ELECTORAL_DATA_INGESTION.md](docs/data/ELECTORAL_DATA_INGESTION.md) | Ingestão de dados eleitorais (Entrega 2) |
| [docs/operations/RUNBOOK.md](docs/operations/RUNBOOK.md) | Operação, backup/restauro, homologação |
| [docs/product/ELECTION_2027_SPEC.md](docs/product/ELECTION_2027_SPEC.md) | Módulo Eleições 2027 — 4 etapas, entidades, prioridades |
| [docs/data/DOMAIN_MODEL.md](docs/data/DOMAIN_MODEL.md) | Modelo de domínio oficial (ADR 0010) |
| [docs/architecture/PLATFORM_ARCHITECTURE.md](docs/architecture/PLATFORM_ARCHITECTURE.md) | Arquitetura geral da plataforma |
| [docs/architecture/DDD_CQRS_CLEAN.md](docs/architecture/DDD_CQRS_CLEAN.md) | DDD + CQRS + Clean Architecture + monorepo |
| [docs/architecture/USE_CASES.md](docs/architecture/USE_CASES.md) | Casos de uso e sequências |
| [docs/architecture/ERD.md](docs/architecture/ERD.md) | Diagrama entidade-relacionamento |
| [docs/product/ACCESS_CONTROL_POLICY.md](docs/product/ACCESS_CONTROL_POLICY.md) | Acesso: público sem login, admin por convite |
| [docs/product/DOCUMENTS_MATRIX.md](docs/product/DOCUMENTS_MATRIX.md) | Matriz dos documentos oficiais exigidos |

## Casos de uso

Diagrama completo e fluxos em [docs/architecture/USE_CASES.md](docs/architecture/USE_CASES.md). Resumo:

| Ator | Caso de uso |
|---|---|
| **Visitante** | Navegar portal, resultados, partidos, candidatos, geografia, Research Desk — **sem conta** |
| **Visitante** | Acompanhar ciclo 2027 por fase (pré/período/votação/pós) |
| **Administrador** | Gerir eleições, resultados, documentos, fontes — rascunho→revisão→publicação |
| **Operador de dados** | Importar e validar dados com fonte |
| **Revisor** | Aprovar conteúdo antes de publicar |
| **Admin geral** | Utilizadores, convites, permissões, auditoria |
| **Sistema** | Ingestão, extração, embeddings, indexação RAG |

## Roadmap — Entregas do MVP

| Entrega | Conteúdo | Estado |
|---|---|---|
| 1 | Fundação (monorepo, Docker Compose, .NET 10, React, Python, Kafka+RabbitMQ) | ✅ Implementada — build OK; runtime Docker pendente |
| 2 | Dados eleitorais (modelo, seed 21 províncias, ingestão) | 🔄 Em curso — domínio escrito; fonte oficial pendente (B5) |
| 3 | Portal público | Não iniciado |
| 4 | Dashboards | Não iniciado |
| 5 | Research Desk (RAG) | Não iniciado |
| 6 | Administração | Não iniciado |
| 7 | Coleta e sinais (4 conectores, normalização, eventos Kafka) | 🔄 Estrutura pronta e testada — aguarda credenciais (B6) |
| 8 | Previsões (atenção→indicadores→modelo calibrado→incerteza) | Não iniciado |
| 9 | Homologação e publicação | Não iniciado |

Pós-MVP: microsserviços em cluster, Kubernetes, detetor de bots, modelo estatístico completo — direção em [docs/architecture/DISTRIBUTED_ARCHITECTURE.md](docs/architecture/DISTRIBUTED_ARCHITECTURE.md) e [ADR 0008](docs/adr/0008-kubernetes.md).

## Segurança, ética e fontes de dados

- **Privacidade:** apenas dados públicos; anonimização; sessão anónima no Research Desk. Consentimento é bloqueio aberto (B7).
- **Fontes oficiais:** CNE (resultados), Diário da República, assembleia, governo — fonte exata de resultados a confirmar (B5).
- **Neutralidade e honestidade preditiva:** mesma cobertura editorial para todos os partidos; previsões sempre com intervalo de incerteza, disclaimer e track record público; menções ≠ votos; atenção digital ≠ intenção de voto.
- **IA:** preferência por modelos locais (Ollama); citações só de registos existentes — a IA nunca inventa fontes.
- **Licença:** código reutilizado do InfraControl é MIT, © 2026 Paulo Mário Valente Bumba.

## Documentação

- [docs/product/](docs/product/) — specs funcionais, acesso, dashboards, admin, testes, matriz
- [docs/governance/](docs/governance/) — proveniência e validação
- [docs/architecture/](docs/architecture/) — plataforma, DDD/CQRS, casos de uso, DER, distribuída, eventos, mensageria, IA, observabilidade, segurança
- [docs/diagrams/](docs/diagrams/) — diagramas Mermaid (.mmd), fonte canónica
- [docs/data/](docs/data/) — inclui ELECTORAL_DATA_INGESTION (Entrega 2)
- [docs/operations/](docs/operations/) — runbook operacional
- [docs/api/](docs/api/) — contratos conceituais de API
- [docs/adr/](docs/adr/) — decisões de arquitetura
- [docs/roadmap/](docs/roadmap/) — roadmap por fases
- [docs/project-progress/](docs/project-progress/) — registos datados
- [docs/auditoria/](docs/auditoria/) — auditoria completa
- [PROJECT_STATUS.md](PROJECT_STATUS.md) — estado real por área
- [AEI.md](AEI.md) — ponto de entrada do pacote de trabalho original
