# AEI — Angola Election Intelligence

## Resumo

O **AEI (Angola Election Intelligence)** é a plataforma pública angolana de inteligência eleitoral preditiva para o ciclo de **2027**. Recolhe sinais de redes sociais e fontes oficiais, organiza a história e os resultados eleitorais de Angola, analisa tudo com IA e produz **estimativas de cenários com incerteza declarada** — aberta a todos, sem login.

**Palavras-chave:** inteligência eleitoral · análise preditiva · redes sociais · transparência · Angola 2027.

## 1. Introdução

Em Angola, a política já não acontece só nos comícios — acontece no Facebook, no TikTok, no YouTube e no X. Milhões de publicações que ninguém consegue ler, medir ou comparar. Ao mesmo tempo, os resultados oficiais de 1992 a 2022 estão dispersos em PDFs e portais, e as previsões públicas são suspeitas — achismo ou propaganda.

O AEI existe para mudar isto: é a plataforma que **recolhe, organiza, mede e prevê** — transformando conversa política dispersa e dados oficiais trancados em informação verificável, pesquisável e honesta. Não é um portal de notícias nem um achismo com gráficos — é um instrumento de inteligência eleitoral com metodologia publicada.

## 2. Objetivo geral

Ser a **referência pública de inteligência eleitoral de Angola** — onde qualquer pessoa encontra dados oficiais organizados, sinais públicos medidos e estimativas honestas sobre 2027, com metodologia publicada e acessível sem barreiras.

### Objetivos específicos

1. Organizar o conhecimento eleitoral (história 1992–2022, partidos, candidatos, resultados).
2. Medir a atenção pública nas redes por plataforma, território e entidade.
3. Prever com honestidade — estimativas calibradas, com incerteza e track record público.
4. Garantir rastreabilidade — toda afirmação com fonte; toda previsão com metodologia.
5. Ser aberto — portal público sem login; Research Desk sem cadastro; administração só por convite.

> Detalhe completo: [docs/product/PRODUCT_GUIDE.md](docs/product/PRODUCT_GUIDE.md) — problema, solução, demonstração por perfil e limitações assumidas.

## 3. O que cada parte faz (casos de uso)

| Módulo | O que faz | Quem usa |
|---|---|---|
| **Portal 2027** (`/2027`) | Acompanha o ciclo por fase: preparação, registo, candidatos, propostas, campanha, votação, resultados | Cidadão |
| **Sinais** (`/2027/sinais`) | Mostra o que as redes dizem sobre candidatos/partidos/temas, por plataforma e província | Cidadão, jornalista, campanha |
| **Previsões** (`/2027/previsoes`) | Estimativas de cenários com intervalo de incerteza, premissas e track record do modelo | Cidadão, analista |
| **Resultados** (`/resultados`) | Resultados oficiais por eleição, partido, província e município — sempre com fonte e validação | Todos |
| **História** (`/historia`, `/eleicoes`) | 1992–2022 com contexto, fontes e lacunas declaradas | Estudante, investigador |
| **Research Desk** (`/research`) | Perguntas em linguagem natural respondidas **só com registos reais**, com citações clicáveis | Jornalista, investigador, cidadão |
| **Geografia** (`/geografia`) | Painéis territoriais com a divisão administrativa vigente na época do dado | Analista |
| **Administração** (`/admin`) | Gestão de dados, fontes, monitorização, coletores, utilizadores, auditoria | Equipa (por convite) |

Casos de uso detalhados e sequências: [docs/architecture/USE_CASES.md](docs/architecture/USE_CASES.md).

## 4. Referência teórico

O AEI adapta metodologias estabelecidas — não inventa métodos:

| Área | Referência | Aplicação |
|---|---|---|
| Análise de sentimento | Pang & Lee — opinion mining | Sentimento/posicionamento por publicação, com confiança |
| Extração de entidades | NER + desambiguação (Jurafsky & Martin) | Publicação → candidato/partido/tema |
| Índice de atenção | Social listening (volume+engagement+sentimento) | `AttentionMetric` por entidade×território×janela |
| Previsão eleitoral | Modelos de sinais + calibração histórica | Regressão/ML sobre resultados 1992–2022 |
| Validação preditiva | Backtesting / walk-forward | `BacktestResult` — prever o passado, medir erro |
| Incerteza | Intervalos de confiança / conformal prediction | Limites sempre visíveis em cada estimativa |
| Pesquisa por IA | RAG — Lewis et al. (2020) | Respostas só com registos existentes + citações |
| Proveniência | W3C PROV / data lineage | `SourceClaim` + `SourceReference` em cada registo |
| Geografia histórica | Versionamento bitemporal | `TerritoryVersion` — divisão vigente na data |

Declaração: o AEI é um projeto cívico-tecnológico, **não um instituto de sondagens** — as previsões são estimativas estatísticas de sinais públicos, não sondagens probabilísticas com amostragem.

## 5. Metodologias

- **Coleta**: apenas APIs oficiais e conteúdo público; sem contorno de autenticação ou limites; credenciais por ambiente, nunca no código.
- **Normalização**: cada publicação vira `SocialContent` (plataforma, autor, data, texto, engajamento, hash) — deduplicação por `ContentHash`.
- **Análise IA**: sentimento, entidades, temas e território — sempre com `model_version` e score de confiança.
- **Predição**: índice de atenção → indicadores → modelo calibrado com resultados oficiais + pesquisas → estimativas com intervalos → backtesting público.
- **Proveniência**: toda afirmação com fonte; três estados de validação; correções versionadas, nunca destrutivas.
- **Governança**: administração por convite, RBAC, AuditLog imutável, neutralidade editorial.

Docs completas: [SOCIAL_COLLECTION_SPEC](docs/product/SOCIAL_COLLECTION_SPEC.md) · [PREDICTION_SPEC](docs/product/PREDICTION_SPEC.md) · [ELECTORAL_DATA_INGESTION](docs/data/ELECTORAL_DATA_INGESTION.md) · [TRANSPARENCY](docs/governance/TRANSPARENCY.md).

## 6. Análise e discussão

### O que o AEI mede — e o que não mede

| Mede | Não mede |
|---|---|
| Atenção digital (menções, engajamento, sentimento) | Intenção de voto |
| Distribuição territorial **com evidência** | Localização do autor pela localização da publicação |
| Resultados oficiais com fonte | "Verdade" política — apresenta fontes, não vereditos |
| Incerteza de cada estimativa | Certeza — toda previsão tem intervalo e track record |

### Limitações assumidas publicamente

- **Viés digital** — quem usa redes não é o eleitorado inteiro.
- **Cobertura de APIs** — nem toda plataforma dá acesso igual; lacunas declaradas.
- **Bots/astroturfing** — podem distorcer sinais; deteção é fase posterior.
- **Primeiras previsões** — sem arquivo de redes de 2022, incerteza alta declarada.
- **Aprovações externas** — Meta, X, YouTube e TikTok exigem credenciais (bloqueio B6).

### Discussão metodológica

A questão central do AEI é: **até que ponto a atenção digital prediz o voto em Angola?** A resposta honesta é que ainda não sabemos — e é por isso que o modelo (a) se calibra com resultados históricos e pesquisas, (b) passa por backtesting obrigatório, e (c) publica os seus erros. Se a relação se provar fraca, o sistema reporta isso em vez de esconder. Esta postura — medir a nossa própria capacidade de previsão — é o que distingue o AEI de um portal de opinióes.

## 7. Arquitetura

Arquitetura **dirigida a eventos e distribuída**: API .NET 10 + serviço Python de IA + frontend React, PostgreSQL como fonte durável, **Kafka para streaming de eventos** e **RabbitMQ para filas de tarefas — ambos via MassTransit**. Clean Architecture + DDD + CQRS.

A administração (com login, por convite) gere eleições, resultados, documentos, fontes, utilizadores e auditoria.

> **Fora do MVP:** cluster Kubernetes, processamento distribuído em múltiplas máquinas, pesquisas próprias com amostragem. A coleta de redes sociais, análise de sinais e **estimativas preditivas fazem parte do produto** — ver [docs/product/MVP_SCOPE.md](docs/product/MVP_SCOPE.md) e [ADR 0009](docs/adr/0009-modelo-preditivo.md).

**Regra metodológica:** menções, sentimento e intenção de voto não são a mesma coisa — estimativas são calibradas, apresentam incerteza e nunca se apresentam como resultado oficial. Resultados oficiais, pesquisas, observações sociais e análises de IA são categorias separadas — nunca misturadas.

## O que já está feito (e o que falta)

```mermaid
flowchart TD
    subgraph Feito
        D1["📚 Documentação completa<br/>45+ docs · 10 ADRs · specs das 9 entregas"]
        D2["🏗️ Fundação técnica<br/>monorepo · Docker Compose · .NET 10 · React · Python"]
        D3["📡 Mensageria<br/>Kafka + RabbitMQ via MassTransit (demo a funcionar)"]
        D4["🗄️ Modelo de dados<br/>19 entidades · 21 províncias · seed"]
        D5["📥 Coletores sociais<br/>FB/YT/X/TikTok estruturados · 11 testes ✓"]
    end

    subgraph EmCurso
        E1["🔄 Entrega 2 — dados eleitorais<br/>falta fonte oficial CNE (B5)"]
    end

    subgraph Falta
        F1["⏳ Portal público · dashboards · Research Desk"]
        F2["⏳ Administração · homologação"]
        F3["⏳ Coleta real — aguarda credenciais (B6)"]
        F4["⏳ Previsões — aguarda dados da Ent. 7"]
    end

    Feito --> EmCurso --> Falta
```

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

## 8. Conclusão

O AEI nasceu de uma constatação simples: **os angolanos merecem melhor informação para decidir o seu futuro.** A política de 2027 já está a acontecer nas redes, nos arquivos e nos resultados oficiais — mas dispersa, ruidosa e sem método.

Este projeto propõe a alternativa: uma plataforma pública que recolhe com autorização, organiza com rigor, mede com IA auditável e prevê com honestidade — sempre com fonte, sempre com incerteza, sempre aberta a todos.

O que o AEI **não** promete é certeza. O que promete é **verificabilidade**: cada número com fonte, cada previsão com margem de erro, cada falha do modelo publicada. Num ambiente onde a informação política é frequentemente opaca ou interessada, essa é a proposta de valor — e a razão de ser do projeto.

*Saber. Medir. Prever — com fonte, com incerteza, para todos.*
