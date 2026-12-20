# AEI — Angola Election Intelligence

Plataforma pública de **inteligência eleitoral, informação histórica e investigação política baseada em dados** sobre Angola — com foco no **ciclo eleitoral de 2027**.

## O que o AEI faz

O público pode, **sem criar conta**:

1. **Acompanhar o ciclo eleitoral 2027** — preparação, registo eleitoral, candidatos, propostas, acontecimentos, votação e resultados.
2. **Consultar a história eleitoral** — eleições de 1992 a 2022, com contexto, fontes e lacunas declaradas.
3. **Explorar resultados** — por eleição, partido, província e município, sempre com fonte e estado de validação.
4. **Conhecer partidos e candidatos** — biografias, trajetórias, programas e declarações documentados.
5. **Investigar com geografia** — painéis por território com a divisão administrativa vigente em cada época.
6. **Usar o AI Research Desk** — perguntas em linguagem natural com citações verificáveis, limites de uso e indicação de incerteza.

A administração (com login, por convite) gere eleições, resultados, documentos, fontes, utilizadores e auditoria.

> **Fora do MVP:** monitoramento de redes sociais, análise de sentimento, modelos preditivos e previsões eleitorais — o AEI **não prevê vencedores**. Ver [docs/product/MVP_SCOPE.md](docs/product/MVP_SCOPE.md) e ADR 0009 (suspenso).

**Princípio editorial:** resultados oficiais, pesquisas, observações públicas e análises de IA são categorias separadas — nunca misturadas. Nenhum número é publicado sem validação e fonte. Menções em redes sociais nunca são apresentadas como intenção de voto.

> **Estado atual:** documentação e arquitetura **completas**; nenhuma funcionalidade implementada. Próximo passo: Entrega 1 (fundação). Ver [PROJECT_STATUS.md](PROJECT_STATUS.md).

## Arquitetura geral

```
Fontes públicas          Pipeline de dados              Inteligência                 Produto
─────────────────        ──────────────────             ────────────                 ────────
CNE / atos oficiais →    Ingestão manual+assistida →   RAG + embeddings          →   API REST (.NET)
Imprensa/documentos      Validação editorial             (pgvector + LLM local)       Frontend React
Partidos/documentos      PostgreSQL (PostGIS+pgvector)   Ollama                        Portal + Admin
                         MinIO (documentos)              ────────────                 Research Desk
                                                      Mensageria: RabbitMQ (se justificado)
```

O MVP é um **monólito modular**: API .NET + serviço Python de IA + frontend React, com PostgreSQL como fonte única de verdade. Clean Architecture + DDD + CQRS — ver [docs/architecture/DDD_CQRS_CLEAN.md](docs/architecture/DDD_CQRS_CLEAN.md) e [docs/architecture/PLATFORM_ARCHITECTURE.md](docs/architecture/PLATFORM_ARCHITECTURE.md).

## Stack tecnológica

| Camada | Tecnologia | Função |
|---|---|---|
| Backend | .NET (ASP.NET Core) | API REST, casos de uso, auth admin, auditoria |
| Frontend | React + TypeScript + Vite | Portal público, `/research`, `/admin` |
| IA/ML | Python + FastAPI | RAG, embeddings, processamento documental |
| LLM local | Ollama | Modelos locais para respostas e embeddings |
| Dados | PostgreSQL (+ PostGIS + pgvector) | Persistência, geo histórica, vetores; MinIO para documentos |
| Cache/Fila | Redis · RabbitMQ + MassTransit | Cache, rate limit; mensageria só quando justificada |
| Infra | Docker / Docker Compose | Ambiente local reproduzível |
| Observabilidade | OpenTelemetry · Prometheus · Grafana | Logs, métricas, tracing |

> Kafka e arquitetura distribuída ficam para pós-MVP — ver [docs/architecture/DISTRIBUTED_ARCHITECTURE.md](docs/architecture/DISTRIBUTED_ARCHITECTURE.md) (direção aceite, ADR 0002).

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
├── backend/               # (Entrega 1) .NET: Domain/Application/Infrastructure/Api/Worker
├── ai-service/            # (Entrega 5) Python/FastAPI + RAG
├── frontend/              # (Entrega 1) React+TS+Vite
├── db/                    # (Entrega 1) migrations + seed
└── infra/                 # (Entrega 1) docker-compose
```

## Documentos-chave

| Documento | Conteúdo |
|---|---|
| [docs/product/FUNCTIONAL_SPECIFICATION.md](docs/product/FUNCTIONAL_SPECIFICATION.md) | Spec funcional **v1.2** — fonte de verdade do produto |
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
| 1 | Fundação (monorepo, Docker Compose, backend .NET, frontend React, auth admin) | **Pronta para iniciar** — arquitetura aprovada em docs |
| 2 | Dados eleitorais (eleições, resultados, partidos, geografia) | Não iniciado |
| 3 | Portal público | Não iniciado |
| 4 | Dashboards | Não iniciado |
| 5 | Research Desk (RAG) | Não iniciado |
| 6 | Administração | Não iniciado |
| 7 | Homologação e publicação | Não iniciado |

Pós-MVP: ingestão de redes sociais, Kafka, microsserviços, Kubernetes, modelo preditivo — direção em [docs/architecture/DISTRIBUTED_ARCHITECTURE.md](docs/architecture/DISTRIBUTED_ARCHITECTURE.md).

## Segurança, ética e fontes de dados

- **Privacidade:** apenas dados públicos; anonimização; sessão anónima no Research Desk. Consentimento é bloqueio aberto (B7).
- **Fontes oficiais:** CNE (resultados), Diário da República, assembleia, governo — fonte exata de resultados a confirmar (B5).
- **Neutralidade:** mesma cobertura editorial para todos os partidos; sem previsões; menções ≠ votos.
- **IA:** preferência por modelos locais (Ollama); citações só de registos existentes — a IA nunca inventa fontes.
- **Licença:** código reutilizado do InfraControl é MIT, © 2026 Paulo Mário Valente Bumba.

## Documentação

- [docs/product/](docs/product/) — specs funcionais, acesso, dashboards, admin, testes, matriz
- [docs/data/](docs/data/) — modelo de domínio, dicionário, geografia
- [docs/governance/](docs/governance/) — proveniência e validação
- [docs/architecture/](docs/architecture/) — plataforma, DDD/CQRS, casos de uso, DER, distribuída
- [docs/api/](docs/api/) — contratos conceituais de API
- [docs/adr/](docs/adr/) — decisões de arquitetura
- [docs/roadmap/](docs/roadmap/) — roadmap por fases
- [docs/project-progress/](docs/project-progress/) — registos datados
- [docs/auditoria/](docs/auditoria/) — auditoria completa
- [PROJECT_STATUS.md](PROJECT_STATUS.md) — estado real por área
- [AEI.md](AEI.md) — ponto de entrada do pacote de trabalho original
