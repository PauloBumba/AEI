# AEI — Angola Election Intelligence

> **O que é:** a plataforma angolana de inteligência eleitoral preditiva para o ciclo de **2027** — coleta sinais públicos, organiza a história e os resultados oficiais, e produz **estimativas com incerteza declarada**. Aberta a todos, sem login.

## Em linguagem simples

Angola vai às urnas em **2027**. Até lá, a conversa política acontece cada vez mais nas redes sociais — mas essa conversa está espalhada, ruidosa e sem método. O AEI existe para a **organizar e medir com honestidade**:

- **Saber o que é facto** — resultados oficiais, leis, calendários, com fonte em cada número.
- **Ver o que as pessoas dizem** — menções, temas e atenção por plataforma, região e candidato.
- **Entender o que pode acontecer** — estimativas de cenários com probabilidade e margem de erro — **sempre declarada**.

Não somos um portal de notícias. Não somos um achismo com gráficos. Somos um instrumento de **inteligência eleitoral verificável**.

## Para quem é

| Quem | O que encontra |
|---|---|
| **Cidadão comum** | Acompanhar 2027 por fase, resultados com fonte, história eleitoral 1992–2022 |
| **Jornalista / investigador** | Research Desk com citações verificáveis, dados territoriais, documentos |
| **Estudante / analista** | Series históricas, painéis por província, metodologia publicada |
| **Partido / campanha** | Presença e atenção digital medida — sem vantagem indevida, mesmas regras para todos |
| **Administrador** | Painel de gestão de dados, fontes, coletores e auditoria (por convite) |

## O que pode fazer (sem criar conta)

1. **Acompanhar o ciclo 2027** — preparação, registo, candidatos, propostas, campanha, votação, resultados.
2. **Explorar sinais** — o que se diz nas redes sobre candidatos, partidos e temas, por plataforma e território.
3. **Ver previsões** — estimativas de cenários com intervalo de incerteza, premissas e histórico de acertos/falhas do modelo.
4. **Consultar a história** — eleições de 1992 a 2022, contexto, fontes e lacunas declaradas.
5. **Explorar resultados** — por eleição, partido, província e município, sempre com fonte e estado de validação.
6. **Investigar com o Research Desk** — perguntas em linguagem natural respondidas **só com registos que existem**, com citações clicáveis.

## Como funciona — o fluxo

```mermaid
flowchart LR
    subgraph Fontes
        F1[Redes sociais<br/>FB · TikTok · YouTube · X]
        F2[Fontes oficiais<br/>CNE · Diário da República]
        F3[Imprensa e documentos]
    end

    subgraph PlataformaAEI["Plataforma AEI"]
        C[Coleta e validação<br/>conectores + agendador]
        K{{Kafka<br/>eventos em tempo real}}
        W[Workers especializados<br/>limpeza · entidades · sentimento<br/>temas · território]
        IA[IA local + externa<br/>análise e embeddings]
        DB[(PostgreSQL<br/>PostGIS + pgvector)]
        P[Motor preditivo<br/>atenção → indicadores → modelo calibrado]
    end

    subgraph Produto
        PR[Portal público<br/>/2027 · /resultados · /previsoes]
        RD[Research Desk<br/>RAG com citações]
        AD[Administração<br/>convite · auditoria]
    end

    F1 & F2 & F3 --> C --> K --> W --> IA --> DB
    DB --> P --> PR
    DB --> PR & RD
    AD --> DB
```

**Regras de ouro do fluxo:**

- Tudo o que é publicado tem **fonte rastreável** — nenhum número aparece sem proveniência.
- Dados oficiais, observações sociais e análises de IA são **categorias separadas** — nunca misturadas.
- Previsões mostram **incerteza e track record** — acertos e falhas, publicamente.

## As 4 capacidades

```mermaid
mindmap
  root((AEI))
    Coleta
      APIs oficiais de redes
      Fontes oficiais CNE
      Imprensa e documentos
    Inteligência IA
      Sentimento e posicionamento
      Entidades e temas
      Território com confiança
    Territorial
      21 províncias Lei 14/24
      Resultados por território
      Painéis geográficos
    Preditivo
      Índice de atenção digital
      Modelo calibrado
      Cenários + incerteza
      Backtesting público
```

## As regras que nos definem

- **Menções ≠ votos.** Popularidade online não é intenção de voto — medimos atenção, não adivinhamos voto.
- **Localização da publicação ≠ localização do autor.** Atribuição territorial só com evidência e nível de confiança.
- **Previsão nunca é resultado.** Toda estimativa tem intervalo de incerteza, premissas e data do modelo.
- **Lacunas são declaradas.** Se não há dados, dizemos que não há dados — nunca inventamos.
- **Mesmas regras para todos.** Neutralidade editorial total; administração só por convite.

## Tecnologia (para quem quiser ver)

API **.NET 10** · Frontend **React + TypeScript** · IA em **Python + FastAPI** · **Kafka** (stream de eventos) + **RabbitMQ** (filas de tarefas) via **MassTransit** · **PostgreSQL + PostGIS + pgvector** · Redis · MinIO · Ollama (LLM local). Detalhes em [README.md](README.md) e [docs/architecture/](docs/architecture/).

## Estado real do projeto

- **Documentação e arquitetura:** completas (45+ documentos, 10 ADRs).
- **Código:** fundação técnica implementada — monorepo, Docker Compose, API .NET com Kafka+RabbitMQ, frontend React, serviço Python com 4 coletores de redes testados.
- **Em curso:** Entrega 2 (dados eleitorais) — modelo de dados e estrutura prontos; resultados oficiais aguardam confirmação da fonte CNE.
- **Bloqueios honestos:** aprovações de API das plataformas (Meta, X, YouTube, TikTok) e verificação de runtime Docker.

Ver [PROJECT_STATUS.md](PROJECT_STATUS.md) para o estado verificável de cada área.

## Mapa da documentação

| Preciso de... | Documento |
|---|---|
| **Entender tudo, em linguagem simples** | **[docs/product/PRODUCT_GUIDE.md](docs/product/PRODUCT_GUIDE.md)** — problema, solução, IA, objetivos, demonstração, metodologias |
| Detalhe técnico do produto | [docs/product/PRODUCT_MASTER.md](docs/product/PRODUCT_MASTER.md) · [FUNCTIONAL_SPECIFICATION.md](docs/product/FUNCTIONAL_SPECIFICATION.md) (v1.3) |
| Ver casos de uso e fluxos | [docs/architecture/USE_CASES.md](docs/architecture/USE_CASES.md) · [docs/diagrams/](docs/diagrams/) |
| Ver o DER (entidades e relações) | [docs/architecture/ERD.md](docs/architecture/ERD.md) · [docs/diagrams/erd.mmd](docs/diagrams/erd.mmd) |
| Ver todas as tabelas e relações | [docs/data/TABLE_INVENTORY.md](docs/data/TABLE_INVENTORY.md) · [docs/diagrams/tables-map.mmd](docs/diagrams/tables-map.mmd) |
| Saber como os dados entram | [docs/data/ELECTORAL_DATA_INGESTION.md](docs/data/ELECTORAL_DATA_INGESTION.md) (eleitoral) · [SOCIAL_COLLECTION_SPEC.md](docs/product/SOCIAL_COLLECTION_SPEC.md) (redes) |
| Saber como as previsões funcionam | [docs/product/PREDICTION_SPEC.md](docs/product/PREDICTION_SPEC.md) · [ADR 0009](docs/adr/0009-modelo-preditivo.md) |
| Arquitetura técnica | [PLATFORM_ARCHITECTURE.md](docs/architecture/PLATFORM_ARCHITECTURE.md) + 14 docs em `docs/architecture/` |
| Decisões tomadas | [docs/adr/](docs/adr/) — 10 ADRs |
| **Transparência e confiança** | **[docs/governance/TRANSPARENCY.md](docs/governance/TRANSPARENCY.md)** — fontes, metodologia, track record, auditoria, correções |
| Estado real | [PROJECT_STATUS.md](PROJECT_STATUS.md) |

---

**AEI — Angola Election Intelligence.** Saber. Medir. Prever — com fonte, com incerteza, para todos.
