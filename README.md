# AEI — Angola Election Intelligence

Plataforma de inteligência artificial para **prever os resultados das eleições em Angola** com base na informação que circula nas redes sociais.

## O problema

As conversas políticas em Angola acontecem sobretudo em redes sociais (Facebook, WhatsApp, TikTok, X), mas não existe um sistema que transforme esse fluxo de informação em sinais úteis: intenção de voto, sentimento, narrativas dominantes e dinâmicas regionais de campanha. Estudos académicos, jornalistas e observadores eleitorais precisam hoje de fazer essa leitura manualmente, sem ferramentas.

## O que o AEI faz

1. **Recolhe** dados públicos de **múltiplas redes sociais** (Facebook, X, TikTok, etc.) sobre temas políticos e eleitorais em Angola.
2. **Processa** o conteúdo com IA (híbrida: modelos locais via Ollama + APIs externas quando justificável): sentimento, tópicos, narrativas, alcance.
3. **Produz** a funcionalidade central: **estimativa de resultados eleitorais** — intenção de voto por partido, por província, com intervalo de confiança, atualizada ao longo da campanha.
4. **Valida** as previsões contra resultados oficiais ao longo do tempo e publica o desempenho da metodologia.

**Audiência:** jornalistas e cidadãos — o produto privilegia clareza, mapas e explicabilidade em vez de APIs complexas.

**Princípio editorial:** previsões são estimativas com incerteza declarada, nunca apresentadas como facto.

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
| Backend | .NET (ASP.NET Core) | API REST, workers, mensageria |
| Frontend | React + TypeScript | Dashboard, visualizações, relatórios |
| IA/ML | Python + Ollama (+ APIs externas pontuais) | Modelos de linguagem; híbrido local/nuvem por custo e privacidade |
| Dados | PostgreSQL | Persistência principal (dados eleitorais, análises) |
| Mensageria | Kafka + RabbitMQ (MassTransit) | Filas de eventos entre coletores, workers e IA |
| Cache | Redis | Cache operacional, filas auxiliares, estado |
| Storage | MinIO | Ficheiros, snapshots, artefactos de modelos |
| Infra | Docker / Docker Compose | Ambiente local reproduzível |

> A stack é uma **proposta em validação** — ver decisões pendentes em [docs/adr/](docs/adr/). Nada disto está implementado.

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

- **Coletor multi-fonte** — conectores por rede social (Facebook/Meta, X, TikTok), desenhados como plugins atrás de uma interface comum. Respeita termos de uso e rate limits.
- **Pipeline de processamento** — ingestão, deduplicação, limpeza, anonimização, normalização (português de Angola, gírias, nomes de partidos).
- **Camada de IA** — sentimento, tópicos, detetor de narrativas, scoring de menções por região/partido. Ollama para modelos locais; APIs externas apenas se aprovadas.
- **Modelo preditivo** — agregação de sinais → estimativa de resultados por partido/província com intervalo de confiança; calibrado com resultados oficiais e metodologia publicada.
- **API e frontend** — dashboards, mapas regionais, séries temporais, relatórios exportáveis.

## Casos de uso

| Ator | Caso de uso | Descrição |
|---|---|---|
| **Cidadão** | Consultar previsão atual | Ver estimativa de resultados por partido/província, com data, incerteza e fontes |
| **Cidadão** | Explorar narrativas | Ver os temas dominantes e como evoluem ao longo do tempo |
| **Jornalista** | Aprofundar uma região | Filtrar previsões e sinais por província/município e período |
| **Jornalista** | Obter relatório/export | Gerar resumo exportável com metodologia e fontes para citar |
| **Investigador/Académico** | Aceder dados via API | Consultar agregados e sinais programaticamente |
| **Admin** | Gerir fontes e coletores | Ativar/pausar conectores, ver estado e erros |
| **Admin** | Gerir modelos de IA | Publicar nova `model_version`, agendar reprocessamento |
| **Admin** | Rever previsões | Aprovar/publicar previsões (human-in-the-loop) |
| **Sistema** | Reprocessar conteúdo | Quando um novo modelo é publicado, re-enfileirar conteúdos em lote |
| **Sistema** | Alertar anomalias | Detectar picos de menções, possível evento noticioso ou ataque de bots |

## Diagramas de fluxo

### Pipeline de dados (visão macro)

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

| Fase | Conteúdo | Estado |
|---|---|---|
| 0 | Documentação, visão, decisões de arquitetura | **Em curso** |
| 1 | Fundação: repositório, Docker, PostgreSQL, CI | Não iniciado |
| 2 | Coletor Facebook + pipeline de ingestão | Não iniciado |
| 3 | Camada de IA (sentimento, tópicos, narrativas) | Não iniciado |
| 4 | Dashboard e API de consulta | Não iniciado |
| 5 | Modelo preditivo + validação com resultados oficiais | Não iniciado |
| 6 | Fontes adicionais (X, TikTok), escala, observabilidade | Não iniciado |

Detalhes em [docs/roadmap/](docs/roadmap/).

## Documentação

- [PROJECT_STATUS.md](PROJECT_STATUS.md) — estado real por área (fonte da verdade do progresso)
- [docs/architecture/](docs/architecture/) — arquitetura proposta
- [docs/adr/](docs/adr/) — decisões de arquitetura
- [docs/roadmap/](docs/roadmap/) — roadmap detalhado
- [docs/project-progress/](docs/project-progress/) — registos datados de progresso
- [AEI.md](AEI.md) — ponto de entrada do pacote de trabalho original
