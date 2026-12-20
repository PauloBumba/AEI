# PROJECT_STATUS — Estado real do AEI

> **Regra fundamental:** nada é marcado como concluído apenas por ter sido planeado ou gerado sem teste. Cada linha deve refletir evidência verificável (código executado, teste passado, decisão documentada).
> Última atualização: 2026-12-19 (revisão pós-Entrega 2)

## Resumo

O AEI está em **fase de implementação**. A Entrega 1 (fundação) está implementada e compilada; a Entrega 2 (dados eleitorais) está em curso — modelo de domínio e seed implementados, resultados oficiais pendentes de fonte (B5). A coleta de redes sociais tem **estrutura implementada e testada**, mas nenhuma plataforma está integrada — todas dependem de credenciais/aprovação. Verificação de runtime Docker ainda pendente.

## Produto (definido)

- **Plataforma de inteligência eleitoral preditiva** (v1.3): coleta de sinais de redes sociais/internet como fonte primária + base histórica + portal público + Research Desk + previsões com incerteza — **sem login público**; administração com login.
- Menções ≠ votos; localização de publicação ≠ localização do autor; previsões nunca apresentadas como resultados oficiais.
- Plano de 9 entregas em `docs/product/MVP_SCOPE.md`.

## Estado por área

| Área | Estado | Evidência / notas |
|---|---|---|
| Produto / especificação | **Definido** | v1.3 em `docs/product/` — visão preditiva + sinais |
| Arquitetura | **Aprovada e documentada** | Arquitetura distribuída oficial (8 camadas); ADRs 0001–0010; Kafka+RabbitMQ via MassTransit |
| Backend (.NET 10) | **Implementado (parcial)** | API + MassTransit (RabbitMQ `aei.demo.tasks`, Kafka `aei.demo.events`) + EF Core; `dotnet build` 0 erros; domínio de 19 entidades + seed + endpoints de leitura escritos — **build final da Entrega 2 pendente de verificação** |
| Frontend (React+TS) | **Implementado (esqueleto)** | `npm run build` OK; página de status consulta API+IA |
| Serviço de IA (Python/FastAPI) | **Implementado (esqueleto + coletores)** | `pytest` 11 passed; módulo `aei_collectors` com 4 coletores, normalização, catálogo, scheduler, eventos Kafka |
| Autenticação | **Não iniciado** | Escopo MVP: somente admin |
| Área pessoal / login público | **Fora do MVP** | — |
| PostgreSQL + PostGIS + pgvector | **Configuração pronta** | Compose + init script; runtime não verificado (pull de imagens falhou no ambiente) |
| MinIO | **Configuração pronta** | Compose; runtime não verificado |
| Redis | **Configuração pronta** | Compose; cache-aside apenas |
| RabbitMQ / MassTransit | **Implementado** | Fila demo + consumer; Outbox real pendente |
| Kafka | **Implementado (stream demo)** | Tópico `aei.demo.events` via MassTransit Rider; tópicos `aei.social.*` definidos em código, sem runtime |
| Fontes de dados (redes sociais) | **Estrutura pronta, não integrada** | 4 coletores estruturados; **0 plataformas com credenciais** — dependem de B6/aprovações; TikTok = acesso restrito |
| Modelo preditivo | **Não iniciado** | ADR 0009 aceite; Entrega 8 |
| Kubernetes | **Adiado** | ADR 0008 com gatilhos objetivos |
| Infraestrutura (Docker, observabilidade, deploy) | **Parcial** | Compose válido; observabilidade (OTel/Prometheus/Grafana) documentada, não implementada |
| Testes | **Parcial** | pytest 11 passed; builds OK; testes de integração Docker pendentes |
| Documentação | **Em curso** | Sincronizada com roadmap de 9 entregas |

## Entregas do MVP

Ver `docs/product/MVP_SCOPE.md` §3 — Entrega 1 concluída com ressalvas; Entrega 2 em curso; Entrega 7 com estrutura adiantada.

## Bloqueios abertos

| ID | Bloqueio | Responsável |
|---|---|---|
| B1 | Repositório/pacote incompleto neste clone (`codigo-base/`, `repositorio/` e vários docs não estão versionados aqui) | Paulo |
| B5 | Fonte oficial dos resultados eleitorais (CNE) — **bloqueia Entrega 2** | Paulo |
| B6 | Aprovações de API das plataformas (Meta, X, YouTube, TikTok) — **bloqueia Entrega 7** | Paulo |
| B7 | Política de consentimento / privacidade | Paulo — Entrega 5 e pós-MVP |
| B8 | Verificação de runtime Docker (pull de imagens falhou: `minio/minio` access denied) | Ambiente |
| B9 | Sede da província de Cubango por confirmar oficialmente (Lei 14/24) | Verificação |

## Critérios para marcar algo como "concluído"

- Código existe no repositório e foi executado com sucesso.
- Testes relevantes passam (e resultados são registados).
- Decisões de arquitetura relevantes têm ADR aprovado.
- Progresso datado registado em `docs/project-progress/`.
