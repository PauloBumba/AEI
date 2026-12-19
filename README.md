# AEI — Angola Election Intelligence

Plataforma pública de **inteligência eleitoral, informação histórica e investigação política baseada em dados** sobre Angola.

## O que o AEI faz

O público pode, **sem criar conta**:

1. **Consultar a história eleitoral** — eleições de 1992 a 2022, com contexto e fontes.
2. **Explorar resultados** — por eleição, partido, província e município, sempre com fonte e estado de validação.
3. **Conhecer partidos e candidatos** — páginas documentadas, sem informação inventada.
4. **Acompanhar acontecimentos, documentos, indicadores e pesquisas** — cada um com proveniência e limitações declaradas.
5. **Usar o AI Research Desk** — perguntas em linguagem natural sobre documentos e dados, com citações verificáveis e limites de uso.

A administração (com login) gere eleições, resultados, documentos, fontes, utilizadores e auditoria.

> **Fora do MVP:** monitoramento massivo de redes sociais, análise de sentimento nacional, modelos preditivos e previsões eleitorais. A arquitetura é preparada para isso (ver [docs/architecture/](docs/architecture/)), mas a prioridade é uma base de dados eleitoral confiável. Ver [docs/product/MVP_SCOPE.md](docs/product/MVP_SCOPE.md).

**Princípio editorial:** resultados oficiais, pesquisas, observações sociais e análises de IA são categorias separadas — nunca misturadas. Nenhum número é publicado sem validação.

> **Estado atual:** fase de conceção e documentação. Nenhuma funcionalidade está implementada. Ver [PROJECT_STATUS.md](PROJECT_STATUS.md).

## Arquitetura geral

```
Fontes de dados          Pipeline de dados              Inteligência                 Produto
─────────────────        ──────────────────             ────────────                 ────────
Facebook/Meta API   →    Ingestão (workers)        →    Modelos de IA           →    API REST
X / TikTok APIs          Fila de mensagens              (sentimento, tópicos,        Frontend React
Outros coletores         Processamento/limpeza           narrativas, previsão)       Dashboard
                         PostgreSQL + Redis              Ollama (local)               Relatórios
                         MinIO (ficheiros)               ────────────
                                                      Mensageria: Kafka + RabbitMQ/MassTransit
```

O design é orientado a eventos: coletores publicam eventos de conteúdo bruto numa fila (Kafka/RabbitMQ), workers consomem, enriquecem e persistem; um segundo estágio de IA consome os dados limpos e gera análises. O frontend consome uma API .NET que agrega resultados.

## Stack tecnológica (proposta)

| Camada | Tecnologia | Função |
|---|---|---|
| Backend | .NET (ASP.NET Core) | API REST, regras de negócio, auth, gestão, auditoria |
| Frontend | React + TypeScript | Portal público, dashboards, Research Desk, admin |
| IA/ML | Python + FastAPI (+ Ollama para modelos locais) | RAG, embeddings, processamento documental, recuperação semântica |
| Dados | PostgreSQL (+ PostGIS + pgvector) | Persistência, geo, vetores; MinIO para documentos |
| Mensageria | RabbitMQ + MassTransit | Filas de tarefas; **Kafka adiado** até conectores distribuídos |
| Cache | Redis | Cache operacional, rate limiting, estado |
| Infra | Docker / Docker Compose | Ambiente local reproduzível |

> A stack segue a especificação funcional; Kafka e cluster distribuído entram quando houver necessidade comprovada. Ver [docs/product/FUNCTIONAL_SPECIFICATION.md](docs/product/FUNCTIONAL_SPECIFICATION.md) e ADRs em [docs/adr/](docs/adr/).

## Estrutura do repositório (alvo)

```
AEI/
├── README.md                  # Este ficheiro
├── PROJECT_STATUS.md          # Estado real do projeto
├── CHANGELOG.md               # Histórico de alterações
├── AEI.md                     # Ponto de entrada do pacote de trabalho
├── docs/
│   ├── architecture/          # Documentos de arquitetura
│   ├── adr/                   # Decisões de arquitetura (ADRs)
│   ├── roadmap/               # Roadmap por fases
│   └── project-progress/      # Registos de progresso datados
├── codigo-base/               # Código-fonte do InfraControl (matéria-prima, NÃO é o AEI)
├── documentacao/              # Auditorias e documentos históricos do pacote
└── repositorio/               # Bundle Git de referência (InfraControl baseline)
```

## Módulos previstos

- **Portal público** — história eleitoral, eleições, resultados, partidos, candidatos, acontecimentos, documentos, geografia, pesquisas, indicadores, fontes, metodologia. Sem login.
- **AI Research Desk** (`/research`) — pesquisa com IA sobre documentos e base de dados, com citações e limites de uso. Sem login.
- **Administração** (`/admin`) — gestão de dados eleitorais, documentos, fontes, utilizadores, permissões, auditoria e operação. Login obrigatório.
- **Serviço de IA** (Python/FastAPI) — RAG, embeddings, processamento documental.
- **Motor de ingestão** (pós-MVP) — conectores de redes sociais, Kafka, workers paralelos, IA distribuída — arquitetura já definida em [docs/architecture/DISTRIBUTED_ARCHITECTURE.md](docs/architecture/DISTRIBUTED_ARCHITECTURE.md).

## Casos de uso

| Ator | Caso de uso | Descrição |
|---|---|---|
| **Visitante** | Navegar o portal | História eleitoral, eleições, resultados, partidos, candidatos, documentos — sem conta |
| **Visitante** | Consultar resultados | Filtrar por eleição, partido, província; ver fonte e estado de validação |
| **Visitante** | Usar o Research Desk | Perguntar em linguagem natural; receber resposta com citações e fontes; limites de uso |
| **Jornalista/Pesquisador** | Investigar com fontes | Cruzar documentos, resultados e notícias; verificar proveniência de cada dado |
| **Administrador** | Gerir dados eleitorais | Criar eleições, importar resultados, gerir partidos/candidatos — fluxo rascunho→revisão→publicação |
| **Operador de dados** | Validar conteúdo | Importar dados, conferir resultados, resolver inconsistências |
| **Revisor** | Rever antes de publicar | Validar extrações de documentos e conteúdos |
| **Admin** | Gerir plataforma | Utilizadores, permissões, conectores, modelos de IA, auditoria |
| **Sistema** | Processar documentos | Extração, embeddings, indexação para o RAG |
| **Sistema** | Aplicar limites | Rate limiting e anti-abuso no Research Desk |

## Diagramas de fluxo

> Os diagramas abaixo representam a **arquitetura alvo pós-MVP** (ingestão distribuída e IA sobre redes sociais). O MVP segue um fluxo mais simples — ver [docs/product/MVP_SCOPE.md](docs/product/MVP_SCOPE.md).

### Pipeline de dados (visão macro — arquitetura alvo, pós-MVP)

```mermaid
flowchart LR
    subgraph Fontes
        FB[Facebook]
        X[X/Twitter]
        TT[TikTok]
        NW[Notícias/Web]
        YT[YouTube]
    end

    subgraph Ingestão
        C1[Coletor FB]
        C2[Coletor X]
        C3[Coletor TT]
        C4[Coletor News]
    end

    K1[(Kafka<br/>aei.content.raw)]
    W1[Worker<br/>limpeza+anonimização]
    PG[(PostgreSQL<br/>contents)]
    K2[(Kafka<br/>aei.content.enriched)]
    W2[Worker IA<br/>sentimento/tópicos/entidades]
    W3[Worker<br/>agregação]
    K3[(Kafka<br/>aei.signals)]
    PR[Modelo<br/>preditivo]
    PRD[(PostgreSQL<br/>predictions)]
    API[API .NET]
    UI[React Dashboard]

    FB --> C1
    X --> C2
    TT --> C3
    NW --> C4
    YT --> C4
    C1 & C2 & C3 & C4 --> K1
    K1 --> W1 --> PG
    W1 --> K2
    K2 --> W2 --> K3
    K3 --> W3
    W3 --> PR --> PRD
    PRD --> API --> UI
```

### Fluxo de uma publicação (sequência)

```mermaid
sequenceDiagram
    participant F as Fonte (ex.: Facebook)
    participant C as Coletor
    participant K as Kafka
    participant W1 as Worker Ingestão
    participant DB as PostgreSQL
    participant W2 as Worker IA
    participant AG as Agregador
    participant PR as Modelo Preditivo

    F->>C: publicação pública
    C->>K: evento aei.content.raw
    K->>W1: consome
    W1->>W1: limpeza, dedup, anonimização
    W1->>DB: processed_content
    W1->>K: evento aei.content.enriched
    K->>W2: consome
    W2->>W2: sentimento, tópicos, entidades (model_version)
    W2->>DB: signal
    Note over AG: job periódico (ex.: diário)
    AG->>DB: lê signals → aggregates
    AG->>PR: aggregates do período
    PR->>DB: nova prediction (append-only, com IC)
```

### Ciclo de vida de uma previsão

```mermaid
stateDiagram-v2
    [*] --> Agregando: período em curso
    Agregando --> EmRevisao: dados suficientes
    EmRevisao --> Publicada: aprovada por humano
    EmRevisao --> Agregando: dados insuficientes
    Publicada --> Arquivada: novo ciclo/superada
    Publicada --> Avaliada: resultados oficiais disponíveis
    Avaliada --> [*]: erro registado p/ calibração
```

## Como executar o ambiente

> **Ainda não existe.** O ambiente Docker/Compose será definido quando a arquitetura for aprovada. Os comandos de validação do código-base do InfraControl (que não é o AEI) estão documentados em [AEI.md](AEI.md).

## Segurança, ética e fontes de dados

- **Privacidade:** recolher apenas dados públicos; anonimizar autores; minimizar dados pessoais. Política de consentimento é um bloqueio aberto (B7).
- **Fontes oficiais:** resultados eleitorais oficiais de Angola (fonte a definir — bloqueio B5).
- **Plataformas:** aprovação Meta para acesso à API do Facebook é necessária (bloqueio B6). WhatsApp não tem API pública de leitura — avaliar alternativas.
- **IA:** preferência por modelos locais (Ollama) para dados sensíveis; decisão de modelos em aberto (B4).
- **Licença:** código reutilizado do InfraControl é MIT, © 2026 Paulo Mário Valente Bumba — preservar o aviso.

## Roadmap (alto nível)

O MVP segue o plano de entregas da especificação ([docs/product/MVP_SCOPE.md](docs/product/MVP_SCOPE.md)):

| Entrega | Conteúdo | Estado |
|---|---|---|
| 1 | Fundação e inventário (monorepo, backend, frontend, BD, auth admin) | **Em curso** (só documentação) |
| 2 | Dados eleitorais (eleições, resultados, partidos, geografia) | Não iniciado |
| 3 | Portal público | Não iniciado |
| 4 | Dashboards | Não iniciado |
| 5 | Research Desk (RAG) | Não iniciado |
| 6 | Administração | Não iniciado |
| 7 | Homologação e publicação do MVP | Não iniciado |

Pós-MVP: monitoramento de redes sociais, IA sobre redes, modelo preditivo, escala distribuída. Detalhes em [docs/roadmap/](docs/roadmap/).

## Documentação

- [docs/product/](docs/product/) — visão do produto, especificação funcional, escopo do MVP
- [PROJECT_STATUS.md](PROJECT_STATUS.md) — estado real por área (fonte da verdade do progresso)
- [docs/architecture/](docs/architecture/) — arquitetura proposta
- [docs/adr/](docs/adr/) — decisões de arquitetura
- [docs/roadmap/](docs/roadmap/) — roadmap detalhado
- [docs/project-progress/](docs/project-progress/) — registos datados de progresso
- [AEI.md](AEI.md) — ponto de entrada do pacote de trabalho original
