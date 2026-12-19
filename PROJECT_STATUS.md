# PROJECT_STATUS — Estado real do AEI

> **Regra fundamental:** nada é marcado como concluído apenas por ter sido planeado ou gerado sem teste. Cada linha deve refletir evidência verificável (código executado, teste passado, decisão documentada).
> Última atualização: 2026-12-19

## Resumo

O AEI está em **fase de conceção e documentação**. Existe um pacote de trabalho com auditoria do código-base InfraControl, mas **nenhuma linha de código do AEI foi escrita, compilada ou testada**. A stack (.NET, React, Python, PostgreSQL, Kafka, RabbitMQ/MassTransit, Redis, MinIO, Ollama) é uma **proposta**, não uma realidade.

## Estado por área

| Área | Estado | Evidência / notas |
|---|---|---|
| Arquitetura | **Proposta** | Stack e fluxo de eventos descritos no [README](README.md) e em [docs/architecture/](docs/architecture/). Nenhuma ADR aprovada ainda. |
| Backend (.NET) | **Não iniciado** | Nenhum projeto .NET do AEI existe. O código em `codigo-base/` é do InfraControl e não compila neste ambiente (NuGet inacessível — verificação de 2026-10-31). |
| Frontend (React) | **Não iniciado** | Nenhuma página do AEI existe. O frontend do InfraControl é referência, não produto. |
| IA / RAG | **Não iniciado** | Nenhum modelo, pipeline ou teste. Decisão de modelos pendente (bloqueio B4). |
| Facebook / Meta | **Não iniciado** | Sem conector, sem credenciais, sem aprovação da Meta (bloqueio B6). |
| Kafka | **Não iniciado** | Sem configuração, sem tópicos, sem produtores/consumidores. |
| RabbitMQ / MassTransit | **Não iniciado** | Idem. Relação Kafka↔RabbitMQ por definir (ver ADR pendente). |
| Redis | **Não iniciado** | Sem cache implementado. |
| PostgreSQL | **Não iniciado** | Sem modelo de dados do AEI. |
| MinIO | **Não iniciado** | Sem storage de artefactos. |
| Infraestrutura (Docker, observabilidade, deploy) | **Não iniciado** | Sem Dockerfile/Compose do AEI. |
| Testes | **Não iniciado** | Nenhum teste do AEI. |
| Documentação | **Em curso** | README, este ficheiro, CHANGELOG, docs/ criados em 2026-12-19. |

## Bloqueios abertos (herdados do pacote original)

| ID | Bloqueio | Responsável |
|---|---|---|
| B1 | Repositório AEI / pacote de trabalho incompleto neste clone (`codigo-base/`, `repositorio/` e vários docs não estão versionados aqui) | Paulo |
| B3 | Acesso ao NuGet / pacotes offline para compilar o backend de referência | Paulo |
| B4 | Decisão de modelos de IA | Paulo |
| B5 | Fonte oficial dos dados eleitorais | Paulo |
| B6 | Aprovação Meta para Facebook | Paulo |
| B7 | Política de consentimento / privacidade | Paulo |

## Critérios para marcar algo como "concluído"

- Código existe no repositório e foi executado com sucesso.
- Testes relevantes passam (e resultados são registados).
- Decisões de arquitetura relevantes têm ADR aprovado.
- Progresso datado registado em `docs/project-progress/`.
