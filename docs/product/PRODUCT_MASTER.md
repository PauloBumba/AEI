# AEI — Documento Mestre do Produto

> **Referência central** para todas as decisões do projeto. Consolida visão, módulos, páginas, modelo conceitual, regras e roadmap.
> Especificação detalhada: [FUNCTIONAL_SPECIFICATION.md](FUNCTIONAL_SPECIFICATION.md) (v1.1).
> Estado: Fase 1 — definição do produto. Última atualização: 2026-12-19.

## 1. Visão e objetivos

O **AEI — Angola Election Intelligence** é uma plataforma pública de informação, inteligência eleitoral, pesquisa e visualização de dados sobre Angola.

Objetivo: reunir num só lugar, de forma **verificável e rastreável**, a história eleitoral angolana — eleições, resultados, partidos, candidatos, documentos, acontecimentos, indicadores — e permitir investigação assistida por IA.

**O que o AEI não é:** um chatbot, um portal de resultados isolado, ou uma máquina de previsões. É uma infraestrutura de conhecimento eleitoral.

## 2. Público e funcionalidades

| Público | Acesso | Função |
|---|---|---|
| **Visitante** | Sem conta | Consultar tudo que é público; usar Research Desk dentro dos limites |
| **Administrador** | Login por convite | Gerir dados, validar, publicar, auditar, configurar |
| **Operador de dados** | Login | Importar, conferir, resolver inconsistências |
| **Revisor de conteúdo** | Login | Validar extrações e conteúdos antes de publicar |
| **Operador técnico** | Login | Monitorar filas, workers, serviços |

Papéis por **permissões configuráveis**, verificadas no backend — nunca só escondidas no frontend.

## 3. Os nove módulos do AEI

| Módulo | Responsabilidade |
|---|---|
| **História** | História política e eleitoral de Angola (contexto, cronologia) |
| **Pessoas** | Biografias, lideranças e trajetórias (só com fontes) |
| **Partidos** | História, dirigentes e participação política |
| **Eleições** | Eleições, candidatos, resultados |
| **Geografia** | Províncias, municípios, comunas e localidades — com vigência histórica |
| **Memória** | Acontecimentos, arquivos e documentos |
| **Indicadores** | Dashboards e análises territoriais |
| **Research Desk** | IA para pesquisa e investigação (público, com limites) |
| **Administração** | Gestão, validação e publicação |

## 4. Áreas e páginas (portal público)

`/`, `/historia`, `/eleicoes`, `/eleicoes/:id`, `/resultados`, `/partidos`, `/partidos/:slug`, `/candidatos`, `/candidatos/:slug`, `/acontecimentos`, `/acontecimentos/:id`, `/documentos`, `/documentos/:id`, `/geografia`, `/pesquisas`, `/indicadores`, `/fontes`, `/metodologia`, `/sobre`, `/research` — lista completa na especificação §3.1.

Administração: `/admin` + 16 sub-rotas (ver especificação §3.3).

## 5. Fluxos de navegação principais

```mermaid
flowchart TD
    HOME[/ Página inicial /] --> HIS[/historia/]
    HOME --> ELE[/eleicoes/]
    HOME --> RES[/resultados/]
    HOME --> PAR[/partidos/]
    HOME --> CAN[/candidatos/]
    HOME --> DOC[/documentos/]
    HOME --> GEO[/geografia/]
    HOME --> IND[/indicadores/]
    HOME --> RES2[/research/]
    ELE --> ELEID[/eleicoes/:id/]
    ELEID --> RESU[/resultados filtrados/]
    PAR --> PARID[/partidos/:slug/]
    CAN --> CANID[/candidatos/:slug/]
    DOC --> DOCID[/documentos/:id/]
    RES2 --> CIT[Resposta com citações<br/>→ abre documentos/fontes]
```

Fluxo de publicação (admin): `rascunho → em_processamento → pendente_revisao → validado → publicado` (+ `rejeitado`, `arquivado`). Nenhum dado numérico é publicado sem validação humana.

## 6. Modelo conceitual das informações

Núcleo relacional:

```
Election ──< ElectionResult >── Party / Candidate
    │                            │
    └──< ResultTerritory >── Territory (Province/Municipality/…)
         (com TerritoryVersion: vigência histórica)

Document ──< DocumentVersion, DocumentSource, DocumentExtraction, DocumentValidation
Source ──< SourceCollection, SourceUpdateHistory
ResearchSession ──< ResearchQuery ──< ResearchAnswer ──< ResearchCitation
Governança: AdminUser, Role, Permission, AuditLog, PublicationStatus, ValidationRecord
```

**Relacionamentos-chave:**
- Um `ElectionResult` liga `Election` + `Party|Candidate` + `Territory` + `VoteCategory`, com `source`, `unit`, `validation_status`.
- Territórios têm **vigência** (`TerritoryVersion`): as fronteiras de 1992 não são as de 2022 — o sistema não pode assumir divisões atuais para dados históricos.
- Todo conteúdo derivado (extração, embedding, resposta de IA) regista proveniência até à fonte.

## 7. Regras de neutralidade e confiabilidade

1. **Separação de evidências**: resultado oficial ≠ pesquisa representativa ≠ pesquisa voluntária ≠ observação social ≠ análise de IA. Nunca misturar.
2. **Nenhum número inventado**: indicadores sem dados mostram "em preparação"; resultados exigem fonte + validação.
3. **IA com citações**: toda resposta do Research Desk referencia documentos/dados usados; declara quando não há evidência.
4. **Neutralidade**: a plataforma não promove partidos; descreve factos documentados.
5. **Biografias só com fonte**: nada de informação pessoal inventada.
6. **Privacidade**: sem login público → sem dados pessoais de visitantes; Research Desk usa sessão anónima + rate limiting.

## 8. Roadmap (8 fases de desenvolvimento)

| Fase | Nome | Conteúdo | Estado |
|---|---|---|---|
| 1 | Definição do produto | Visão, módulos, páginas, navegação, regras | **Em curso** |
| 2 | Modelagem dos dados | Representação de Angola, territórios, candidatos, eleições, documentos | Pendente |
| 3 | Arquitetura técnica | Backend .NET, React, IA Python, PostgreSQL/PostGIS/pgvector, mensageria, storage | Proposta (ADRs) |
| 4 | Design e experiência | Páginas, layouts, navegação, painéis, mapas, Research Desk | Pendente |
| 5 | Desenvolvimento do MVP | Portal, história, candidatos, partidos, territórios, resultados, admin | Pendente |
| 6 | Inteligência artificial | Pesquisa documental, RAG, respostas com fontes | Pendente |
| 7 | Inteligência territorial e monitoramento | Painéis geográficos, fontes públicas, menções, indicadores | Pendente |
| 8 | Homologação e publicação | Testes, segurança, validação histórica, desempenho, deploy | Pendente |

> As 7 "entregas" do MVP_SCOPE mapeiam-se nestas fases — a numeração difere ligeiramente; ambas são válidas, o ROADMAP.md usa as entregas.

## 9. Arquitetura inicial e decisões pendentes

**Definido:**
- Backend .NET, frontend React+TS, serviço de IA Python+FastAPI, PostgreSQL+PostGIS+pgvector, MinIO, Redis, RabbitMQ/MassTransit (candidato), Docker Compose.
- Arquitetura alvo distribuída/paralela/resiliente em 8 domínios (ADR 0002 — aceite como direção).

**Pendente (ADRs propostos):**
- 0001 Stack e broker (Kafka vs. RabbitMQ) — **Kafka adiado para pós-MVP**
- 0003 Fontes de dados — pós-MVP
- 0004 Modelo de dados físico
- 0005 IA distribuída — MVP usa RAG simples primeiro
- 0006 Resiliência
- 0007 Privacidade/editorial
- 0008 Kubernetes — adiado
- 0009 Modelo preditivo — pós-MVP

## 10. Ciclo de trabalho acordado

Para cada funcionalidade, **nunca programar tudo de uma vez**:

1. Definir o requisito.
2. Documentar o funcionamento esperado.
3. Aprovar arquitetura e modelo de dados.
4. Implementar **uma** funcionalidade.
5. Testar e validar.
6. Atualizar a documentação.
7. Avançar para a próxima.

Registos permanentes: ADRs (`docs/adr/`), critérios de aceitação, `PROJECT_STATUS.md` (estado real), `docs/project-progress/` (datas).

## 11. Estado do repositório

- **Código do AEI: não existe.** Só documentação.
- `codigo-base/` (InfraControl .NET+React) é matéria-prima de referência — **não está neste clone** (bloqueio B1). Se/quando chegar, é candidato a reutilização seletiva, nunca produto.
- Primeiro passo prático: **Fase 2 — modelagem dos dados** (a fundação de tudo o resto).
