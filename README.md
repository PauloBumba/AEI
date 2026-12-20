# AEI — Angola Election Intelligence

## A plataforma que transforma conversa política em inteligência verificável

**Angola decide o seu futuro em 2027. O AEI garante que essa decisão seja informada.**

Em Angola, a política já não acontece só nos comícios — acontece no Facebook, no TikTok, no YouTube e no X. Milhões de publicações, reações e debates que ninguém consegue ler, medir ou comparar. Ao mesmo tempo, os resultados oficiais e a história eleitoral estão dispersos, em formatos difíceis de consultar e sem ligação entre si.

O **AEI (Angola Election Intelligence)** resolve isto: é a plataforma pública que **recolhe, organiza, mede e prevê** — juntando fontes oficiais, história eleitoral e sinais das redes sociais numa só ferramenta de inteligência.

### O problema que resolvemos

| Sem o AEI | Com o AEI |
|---|---|
| Resultados oficiais perdidos em PDFs e portais | Resultados por província/município, pesquisáveis, sempre com fonte |
| Conversa política invisível nas redes | Sinais medidos por plataforma, região e candidato |
| Previsões = achismo ou propaganda | Estimativas com probabilidade, intervalo de incerteza e histórico de acertos |
| História eleitoral fragmentada | 1992–2022 num só lugar, com lacunas declaradas |
| Perguntas políticas sem resposta | Research Desk que só responde com registos reais e citações |

> **Guia completo:** [docs/product/PRODUCT_GUIDE.md](docs/product/PRODUCT_GUIDE.md) explica o problema, a solução, o papel da IA e das redes sociais, objetivos, demonstração prática e metodologias — para qualquer pessoa.

### O que torna o AEI diferente

- **Aberto a todos, sem login** — cidadão, jornalista, estudante, investigador, campanha. A informação eleitoral pertence a todos.
- **Transparente por arquitetura** — cada número tem fonte, cada previsão tem incerteza e track record, cada ação admin fica auditada — ver [docs/governance/TRANSPARENCY.md](docs/governance/TRANSPARENCY.md).
- **Honesto por desenho** — menções não são votos, popularidade online não é intenção de voto, e toda previsão mostra o seu grau de incerteza. As nossas falhas de previsão ficam públicas.
- **Rastreável** — cada número tem fonte. Se não há dados, dizemos que não há dados.
- **Angolano e territorial** — desenhado para as 21 províncias, a divisão administrativa real e a realidade política de Angola.

### Para quem é

**Cidadãos** que querem acompanhar 2027 com método · **jornalistas e investigadores** que precisam de fontes citáveis · **estudantes e analistas** que estudam a democracia angolana · **campanhas e partidos** que querem medir a sua presença digital com as mesmas regras para todos · **instituições** que precisam de dados eleitorais fiáveis.

### O que pode fazer hoje — sem criar conta

1. **Acompanhar o ciclo eleitoral 2027** — preparação, registo eleitoral, candidatos, propostas, acontecimentos, votação e resultados.
2. **Explorar sinais e previsões** — menções, sentimento e alcance por plataforma/região/candidato; estimativas de cenários com probabilidade e intervalo de incerteza (ADR 0009).
3. **Consultar a história eleitoral** — eleições de 1992 a 2022, com contexto, fontes e lacunas declaradas.
4. **Explorar resultados** — por eleição, partido, província e município, sempre com fonte e estado de validação.
5. **Conhecer partidos e candidatos** — biografias, trajetórias, programas e declarações documentados.
6. **Investigar com geografia** — painéis por território com a divisão administrativa vigente em cada época.
7. **Usar o AI Research Desk** — perguntas em linguagem natural com citações verificáveis, limites de uso e indicação de incerteza.

1. **Acompanhar o ciclo eleitoral 2027** — preparação, registo eleitoral, candidatos, propostas, acontecimentos, votação e resultados.
2. **Explorar sinais e previsões** — menções, sentimento e alcance por plataforma/região/candidato; estimativas de cenários com probabilidade e intervalo de incerteza (ADR 0009).
3. **Consultar a história eleitoral** — eleições de 1992 a 2022, com contexto, fontes e lacunas declaradas.
4. **Explorar resultados** — por eleição, partido, província e município, sempre com fonte e estado de validação.
5. **Conhecer partidos e candidatos** — biografias, trajetórias, programas e declarações documentados.
6. **Investigar com geografia** — painéis por território com a divisão administrativa vigente em cada época.
7. **Usar o AI Research Desk** — perguntas em linguagem natural com citações verificáveis, limites de uso e indicação de incerteza.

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
