# AEI — Casos de Uso e Diagramas de Funcionamento

> Base: `FUNCTIONAL_SPECIFICATION.md` v1.3 + `ELECTION_2027_SPEC.md` + `DOMAIN_MODEL.md` + `SOCIAL_COLLECTION_SPEC.md` + `PREDICTION_SPEC.md`.
> Todos os casos de uso públicos **não exigem login**; apenas os administrativos autenticam.

## 1. Diagrama de casos de uso (atores)

```mermaid
flowchart LR
    subgraph Atores
        V[Visitante público]
        AG[Admin geral]
        OD[Operador de dados]
        RC[Revisor de conteúdo]
        OT[Operador técnico]
    end

    subgraph PortalPublico["Portal público — sem login"]
        UC1[Consultar história e eleições]
        UC2[Ver resultados por território]
        UC3[Explorar partidos e candidatos]
        UC4[Consultar documentos e fontes]
        UC5[Explorar geografia/painéis]
        UC6[Usar Research Desk]
        UC7[Acompanhar ciclo 2027]
        UC15[Explorar sinais e previsões]
    end

    subgraph Administracao["Administração — login obrigatório"]
        UC8[Gerir eleições/resultados]
        UC9[Gerir partidos/pessoas/candidaturas]
        UC10[Gerir documentos e fontes]
        UC11[Rever e publicar conteúdo]
        UC12[Gerir utilizadores e permissões]
        UC13[Monitorizar sistema e IA]
        UC14[Consultar auditoria]
        UC16[Gerir catálogo de monitorização]
        UC17[Gerir coletores e execuções]
    end

    V --> UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7 & UC15
    AG --> UC8 & UC9 & UC10 & UC11 & UC12 & UC13 & UC14 & UC16 & UC17
    OD --> UC8 & UC9 & UC10
    RC --> UC11
    OT --> UC13 & UC17
```

## 2. Casos de uso detalhados — portal público

### UC-P01 — Consultar eleição e resultados
- **Ator:** visitante · **Pré-cond:** nenhum
- **Fluxo:** `/eleicoes` → filtra → `/eleicoes/:id` → separadores resultados/documentos/fontes
- **Regras:** só dados `published`; cada resultado com fonte+validação; "sem dados" honesto
- **Pós-cond:** visitante compreende resultado e sua proveniência

### UC-P02 — Explorar território
- **Ator:** visitante
- **Fluxo:** `/geografia` → escolhe província → município → (comuna/localidade se houver dados) → painel territorial
- **Regras:** divisão territorial **da época** da eleição; cobertura visível; menções só com evidência
- **Variantes:** ranking "mais votado" (resultado oficial) vs. "mais mencionado" (atenção digital, Entrega 7) vs. "estimativa preditiva" (Entrega 8) — **categorias nunca misturadas**)

### UC-P03 — Perfil de candidato
- **Ator:** visitante
- **Fluxo:** `/candidatos/:slug` → biografia → trajetória → eleições → propostas → declarações → fontes
- **Regras:** cada secção com fonte; estados de candidatura explícitos (2027); navegação cruzada para partido/eleições/territórios

### UC-P04 — Usar Research Desk
- **Ator:** visitante
- **Fluxo:** `/research` → pergunta → resposta com citações → abre documentos usados
- **Regras:** rate limit; citações só de registos existentes/publicados; declara "sem informação"; sessão anónima
- **Alternativos:** limite atingido → mensagem + temporização; serviço IA em baixo → fallback ou indisponível honesto

### UC-P05 — Acompanhar ciclo 2027
- **Ator:** visitante
- **Fluxo:** `/2027` → fase atual → cronologia → candidatos (por estado) → propostas → acontecimentos → resultados (quando existirem)
- **Regras:** marcos oficiais datados; resultados provisórios etiquetados

### UC-P06 — Explorar sinais e previsões
- **Ator:** visitante
- **Fluxo:** `/2027/sinais` → atenção por plataforma/região/candidato → `/2027/previsoes` → estimativas com intervalo de incerteza + cenários + track record
- **Regras:** menções ≠ votos; atenção ≠ intenção de voto; toda estimativa com incerteza, disclaimer e data do modelo; nunca apresentada como resultado oficial; dados insuficientes → dito honestamente

## 3. Casos de uso — administração

### UC-A01 — Importar e validar resultados
- **Ator:** operador de dados → revisor
- **Fluxo:** upload/insert → `pending_review` → revisor valida contra fonte → `provisional_published` → (após oficial) `final_published`
- **Regras:** nunca publicar sem validação; versionamento preserva histórico; AuditLog em cada passo

### UC-A02 — Publicar conteúdo factual
- **Ator:** operador/revisor
- **Fluxo:** criar claim/biografia/evento → draft → in_review → published
- **Regras:** `SourceClaim` obrigatório; estado `verified` exigido; quem cria não publica (se papéis separados)

### UC-A03 — Gestão de utilizadores
- **Ator:** admin geral
- **Fluxo:** convidar (email+papel) → link único → aceite → active → (suspender/revogar quando necessário)
- **Regras:** último admin geral não pode ser suspenso; convites expiram

### UC-A05 — Gerir catálogo de monitorização
- **Ator:** admin geral / operador de dados
- **Fluxo:** registar fonte/página/termo → associar a candidato/partido/tema (associação editorial, não automática) → ativar
- **Regras:** fontes oficiais prioritárias; associação nunca implica apoio; auditoria de alterações

### UC-A06 — Gerir coletores e execuções
- **Ator:** operador técnico / admin geral
- **Fluxo:** configurar credenciais por ambiente → agendar coleta → monitorizar execuções (sucesso/falha/itens) → reprocessar falhas
- **Regras:** coleta fora da API HTTP; credenciais nunca no código; plataforma sem credencial = estado `requires_credentials`, nunca simulação; DLQ inspecionada

### UC-A04 — Processar documento (RAG)
- **Ator:** operador técnico / sistema
- **Fluxo:** upload → MinIO → extração → embeddings → pgvector → índice
- **Regras:** extração nunca publica sozinha; `model_version` registada

## 4. Diagramas de sequência — fluxos críticos

### Consulta pública de resultados

```mermaid
sequenceDiagram
    participant U as Visitante
    participant FE as React Portal
    participant API as .NET API
    participant DB as PostgreSQL

    U->>FE: /resultados?election=2022&province=luanda
    FE->>API: GET /api/public/elections/{id}/results?...
    API->>DB: query published results + territory_version
    DB-->>API: rows (votes, pct, source, validation)
    API-->>FE: JSON + metadados de fonte
    FE-->>U: tabela/mapa com fonte e validação
```

### Publicação de conteúdo (com validação)

```mermaid
sequenceDiagram
    participant OD as Operador dados
    participant RC as Revisor
    participant API as .NET API
    participant DB as PostgreSQL

    OD->>API: POST /api/admin/claims (draft)
    API->>DB: insert + AuditLog
    OD->>API: submit review
    RC->>API: GET /api/admin/review queue
    RC->>API: POST /claims/{id}/verify (published)
    API->>DB: update status + PublicationStatus + AuditLog
    Note over DB: só agora aparece em /api/public/*
```

### Pergunta ao Research Desk

```mermaid
sequenceDiagram
    participant U as Visitante
    participant FE as React /research
    participant API as .NET API
    participant IA as Python/FastAPI
    participant V as pgvector
    participant LLM as Ollama/Provider

    U->>FE: pergunta
    FE->>API: POST /api/public/research/query
    API->>API: rate limit + anonymous session
    API->>IA: forward query
    IA->>V: embedding → top-k docs
    IA->>LLM: prompt com contexto recuperado
    LLM-->>IA: resposta + citações
    IA->>IA: validar citações (só registos existentes)
    IA-->>API: answer + citations + model_version
    API-->>FE: resposta
    FE-->>U: texto + citações clicáveis
```

### Ingestão de sinal social (coleta → Kafka)

```mermaid
sequenceDiagram
    participant SCH as Agendador (worker)
    participant COL as Collector (FB/YT/X/TikTok)
    participant API as Plataforma externa
    participant K as Kafka aei.social.*
    participant DB as PostgreSQL

    SCH->>COL: run(target) — por fonte, fora da API HTTP
    COL->>API: GET dados públicos (API oficial)
    API-->>COL: itens + métricas
    COL->>COL: normalizar SocialContent + dedup (ContentHash)
    COL->>K: SocialContent.Collected.v1 (raw)
    COL->>K: MetricsUpdated.v1 (periódico, fluxo separado)
    Note over COL,K: falha → CollectionFailed.v1 + run-log
```

### Geração de previsão (atenção → estimativa)

```mermaid
sequenceDiagram
    participant DATA as AttentionMetric (agregados)
    participant HIST as Resultados oficiais + pesquisas
    participant MODEL as Modelo calibrado (Python)
    participant DB as PostgreSQL
    participant PUB as /2027/previsoes

    DATA->>MODEL: índice de atenção por entidade/território/janela
    HIST->>MODEL: calibração (resultados 1992-2022 + PollingSurvey)
    MODEL->>MODEL: backtesting (BacktestResult)
    MODEL->>DB: PredictionRun + Estimates (ponto + limites) + Scenarios
    PUB->>DB: lê estimativas ativas
    Note over PUB: disclaimer + incerteza + track record — nunca "resultado oficial"
```

## 5. Regras transversais de funcionamento

- **Leitura pública**: `/api/public/*` serve apenas `publication_status=published`.
- **Escrita admin**: `/api/admin/*` exige JWT + policy; mutações geram `AuditLog`.
- **Separação publicação**: conteúdo só fica visível após `published`.
- **Versionamento**: resultados e documentos nunca se sobrescrevem destrutivamente.
