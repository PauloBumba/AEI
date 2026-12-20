# AEI — Documento Mestre do Produto

> **Referência central** para todas as decisões do projeto. Consolida visão, módulos, páginas, modelo conceitual, regras e roadmap.
> Especificação detalhada: [FUNCTIONAL_SPECIFICATION.md](FUNCTIONAL_SPECIFICATION.md) (v1.2) + [ELECTION_2027_SPEC.md](ELECTION_2027_SPEC.md) (módulo 2027).
> Estado: Fase 1 — definição do produto. Última atualização: 2026-12-19.

## 1. Visão e objetivos

O **AEI — Angola Election Intelligence** é uma **plataforma de inteligência eleitoral e análise preditiva** para Angola — com foco no ciclo eleitoral de 2027 — e, em simultâneo, uma enciclopédia histórica, política e eleitoral com inteligência territorial e memória pública.

**Foco estratégico (v1.4):** o produto prioritário é o **AEI 2027 — Central de Acompanhamento e Inteligência do Ciclo Eleitoral**: coleta de sinais públicos (redes sociais, notícias, fontes oficiais), processamento por IA e **estimativas de cenários com incerteza** (ADR 0009 reativado). A história eleitoral (1992–2022) e os resultados oficiais são a base e a âncora de calibração. Especificação do módulo: [ELECTION_2027_SPEC.md](ELECTION_2027_SPEC.md).

Três dimensões (v1.2):

1. **Conhecer** — história de Angola, pessoas, partidos, instituições, acontecimentos.
2. **Investigar** — eleições, resultados, territórios, documentos, relações históricas.
3. **Compreender** — dados, painéis e IA para pesquisar e comparar com fontes verificáveis.

Qualquer pessoa — mesmo sem conhecimento político — deve conseguir entrar e aprender. Toda informação biográfica/histórica exige fonte, data, contexto e verificação; **o AEI nunca escreve biografias inventadas por IA**.

**O que o AEI não é:** um chatbot, um portal de resultados isolado, ou uma fonte de certezas — é uma infraestrutura de conhecimento e inteligência eleitoral que **estima cenários com incerteza declarada**. Previsões nunca se apresentam como resultados oficiais.

## 1.1 As oito áreas do portal

História de Angola · Pessoas e lideranças · Partidos políticos · Eleições e resultados · Geografia política · Acontecimentos e memória · Dados e inteligência · AI Research Desk.

## 2. Público e funcionalidades

| Público | Acesso | Função |
|---|---|---|
| **Visitante** | Sem conta | Consultar tudo que é público; usar Research Desk dentro dos limites |
| **Administrador** | Login por convite | Gerir dados, validar, publicar, auditar, configurar |
| **Operador de dados** | Login | Importar, conferir, resolver inconsistências |
| **Revisor de conteúdo** | Login | Validar extrações e conteúdos antes de publicar |
| **Operador técnico** | Login | Monitorar filas, workers, serviços |

Papéis por **permissões configuráveis**, verificadas no backend — nunca só escondidas no frontend.

## 3. Os módulos do AEI

| Módulo | Responsabilidade |
|---|---|
| **História** | História política e eleitoral de Angola (contexto, cronologia, capítulos por eleição) |
| **Pessoas** | Biografias, lideranças, trajetórias, cargos e legado documentado (só com fontes) |
| **Partidos** | História, dirigentes, programas, participação eleitoral |
| **Eleições** | Eleições, candidatos, resultados |
| **Geografia** | Províncias, municípios, comunas e localidades — vigência histórica, PostGIS; base da inteligência territorial |
| **Memória** | Acontecimentos, arquivos, documentos, discursos, "Memória Política e Institucional" |
| **Indicadores** | Dashboards, comparações e análise territorial; **dois rankings independentes**: mais votado (oficial) vs. mais mencionado (atenção pública) |
| **Sinais e Previsões** | Coleta de publicações públicas, classificação IA, atenção por plataforma/região, estimativas de cenários com incerteza (ADR 0009) |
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
2. **Dois rankings independentes**: "mais votado" (dados oficiais) e "mais mencionado" (atenção pública) nunca se combinam; menção não é voto — a conversão em estimativa exige modelo calibrado (ADR 0009).
3. **Localização só com evidência**: menção sem prova territorial fica "localização desconhecida" — nunca inferida.
4. **Nenhum número inventado**: indicadores sem dados mostram "em preparação"; resultados exigem fonte + validação.
5. **Ausência de dados ≠ zero**: distinguir "sem dados" de "zero votos".
6. **Geografia histórica**: divisões administrativas têm vigência; resultado de 2008 não se associa a limites atuais sem correspondência documentada.
7. **IA com citações**: toda resposta do Research Desk referencia documentos/dados usados; declara quando não há evidência.
8. **Neutralidade**: a plataforma não promove partidos; descreve factos documentados.
9. **Biografias só com fonte**: cada informação biográfica/histórica tem fonte, data, contexto e verificação — nada de texto inventado por IA.
10. **Legado sem selo**: legado é coleção de factos e interpretações identificadas, não aprovação do AEI.
11. **Privacidade**: sem login público → sem dados pessoais de visitantes; Research Desk usa sessão anónima + rate limiting.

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
- 0003 Fontes de dados — **aceite (revisto v1.3)**: redes sociais = fonte primária
- 0004 Modelo de dados físico
- 0005 IA distribuída — MVP usa RAG + análise de sinais local (Ollama)
- 0006 Resiliência
- 0007 Privacidade/editorial
- 0008 Kubernetes — adiado
- 0009 Modelo preditivo — **ACEITE (reativado v1.3)**: estimativas com incerteza, calibração e backtesting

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
