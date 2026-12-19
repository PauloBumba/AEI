# PROJECT_STATUS — Estado real do AEI

> **Regra fundamental:** nada é marcado como concluído apenas por ter sido planeado ou gerado sem teste. Cada linha deve refletir evidência verificável (código executado, teste passado, decisão documentada).
> Última atualização: 2026-12-19

## Resumo

O AEI está em **fase de conceção e documentação**. Existe um pacote de trabalho com auditoria do código-base InfraControl, mas **nenhuma linha de código do AEI foi escrita, compilada ou testada**. A especificação funcional do produto está definida (`docs/product/`); a implementação segue o plano de 7 entregas do MVP.

## Produto (definido)

- Plataforma pública de inteligência eleitoral: história, resultados, partidos, candidatos, documentos, indicadores, Research Desk com IA — **sem login público**; administração com login.
- MVP = base de dados eleitoral confiável + portal + dashboards + Research Desk + admin.
- Pós-MVP: monitoramento de redes sociais, IA sobre redes, modelo preditivo.

## Estado por área

| Área | Estado | Evidência / notas |
|---|---|---|
| Produto / especificação | **Definido** | `docs/product/PRODUCT_VISION.md`, `FUNCTIONAL_SPECIFICATION.md`, `MVP_SCOPE.md` |
| Arquitetura | **Proposta + direção aceite** | ADR 0002 aceite; demais ADRs propostos; Kafka/K8s adiados para pós-MVP |
| Backend (.NET) | **Não iniciado** | Nenhum projeto .NET do AEI existe |
| Frontend (React) | **Não iniciado** | Nenhuma página do AEI existe |
| Serviço de IA (Python/FastAPI, RAG) | **Não iniciado** | Nenhum modelo, pipeline ou teste |
| Autenticação | **Não iniciado** | Escopo MVP: somente admin |
| Área pessoal / login público | **Fora do MVP** | Removido por decisão de produto |
| PostgreSQL + PostGIS + pgvector | **Não iniciado** | Modelo funcional definido; físico pendente |
| MinIO | **Não iniciado** | — |
| Redis | **Não iniciado** | Cache/rate limiting quando necessário |
| RabbitMQ / MassTransit | **Não iniciado** | Candidato na Entrega 1 se justificável |
| Kafka | **Adiado (pós-MVP)** | Só com conectores distribuídos |
| Fontes de dados (redes sociais) | **Adiado (pós-MVP)** | ADR 0003 proposto |
| Modelo preditivo | **Adiado (pós-MVP)** | ADR 0009 proposto |
| Kubernetes | **Adiado** | ADR 0008 com gatilhos objetivos |
| Infraestrutura (Docker, observabilidade, deploy) | **Não iniciado** | — |
| Testes | **Não iniciado** | — |
| Documentação | **Em curso** | README, PROJECT_STATUS, CHANGELOG, docs/ |

## Entregas do MVP

Ver `docs/product/MVP_SCOPE.md` — todas as 7 entregas **não iniciadas** (Entrega 1 em preparação: documentação).

## Bloqueios abertos

| ID | Bloqueio | Responsável |
|---|---|---|
| B1 | Repositório/pacote incompleto neste clone (`codigo-base/`, `repositorio/` e vários docs não estão versionados aqui) | Paulo |
| B3 | Acesso ao NuGet / pacotes offline para compilar o backend de referência | Paulo |
| B5 | Fonte oficial dos resultados eleitorais (CNE) | Paulo |
| B6 | Aprovação Meta para Facebook | Paulo — **pós-MVP** |
| B7 | Política de consentimento / privacidade | Paulo — Entrega 5 e pós-MVP |

## Critérios para marcar algo como "concluído"

- Código existe no repositório e foi executado com sucesso.
- Testes relevantes passam (e resultados são registados).
- Decisões de arquitetura relevantes têm ADR aprovado.
- Progresso datado registado em `docs/project-progress/`.
