# AEI — Estratégia de Testes e Qualidade

> Objetivo: garantir que "funciona" significa executado e validado — nada conta como entregue sem evidência.

## 1. Pirâmide de testes

```
        E2E (poucos, fluxos críticos)
      Integração (APIs, BD, serviços)
    Unitários (regras de negócio, domínio)
  Contratos (API pública/admin)
```

## 2. Tipos de teste

| Tipo | O que cobre | Ferramenta (prevista) |
|---|---|---|
| **Unitários** | Regras de domínio: state machines (candidacy, publication, result versions), proveniência, regras anti-enviesamento | xUnit (.NET), pytest (Python), Vitest (React) |
| **Integração** | API↔PostgreSQL, MinIO, Redis; serviço IA↔pgvector | Testcontainers ou Docker Compose de teste |
| **Contratos de API** | `/api/public/*` e `/api/admin/*` contra `API_CONTRACTS.md` | Pact ou testes de snapshot OpenAPI |
| **Autorização/segurança** | Policies admin, endpoints públicos não expõem não-publicados, rate limiting, JWT | Testes de integração de auth |
| **Qualidade/consistência de dados** | Toda `SourceClaim` tem fonte; `ElectoralResult` tem territory_version; null≠0≠unknown; nada publicado sem validação | Testes de invariante no domínio + queries de auditoria |
| **Ingestão/processamento** | Importação de resultados, extração documental, dedup | Fixtures + testes de pipeline |
| **RAG e citações** | Respostas só com citações existentes; "sem informação" correto; versões de modelo | Golden dataset + testes do serviço IA |
| **Desempenho** | Paginação, queries pesadas (agregações territoriais), cache | k6/Benchmarks — na Entrega 7 |
| **Acessibilidade** | Navegação por teclado, contraste, leitores de tela | axe-core + revisão manual |
| **Interface** | Componentes React, estados vazio/loading/erro | Vitest + Testing Library |
| **Recuperação/backup** | Backup PostgreSQL/MinIO e restauro testado | Runbook + teste agendado |

## 3. Critérios mínimos por entrega

| Entrega | Critério mínimo |
|---|---|
| Fundação | `dotnet build`+testes OK; `npm run build`+testes OK; Compose sobe; health checks |
| Dados eleitorais | Invariantes de dados validadas; importação de resultados com fonte; testes de versionamento |
| Portal | Páginas renderizam dados reais; estados vazios honestos; acessibilidade básica |
| Dashboards | Indicadores com fonte; nenhum número sem validação; responsivo |
| Research Desk | Citações 100% válidas no golden dataset; limites aplicados; sem conta |
| Admin | Permissões verificadas no backend (testes negativos); AuditLog em mutações |
| Homologação | Testes E2E dos fluxos críticos; backup/restauro testado; segurança básica |

## 4. Regras

1. **Nenhuma funcionalidade "pronta" sem testes a passar** — código sem teste = não homologado.
2. **Dados de teste são sintéticos e marcados** — nunca dados fictícios apresentados como reais.
3. **Regressão obrigatória** — suite completa antes de cada merge para `main`.
4. **Rastreabilidade** — resultados de testes registados em `docs/project-progress/`.
5. **Ambiente de staging** para testes de falha/recuperação antes de produção.

## 5. Cobertura de dados (testes específicos do domínio)

- `SourceClaim` sem `source_id` → inválido.
- `ElectoralResult` com `territory_version` inexistente → inválido.
- Publicação sem `verified` → bloqueada.
- `Candidacy` com transição de estado inválida → rejeitada.
- Resultado `null` vs `0` vs `unknown` → distinguidos corretamente.
- Resposta de IA com citação para registo inexistente → rejeitada.

## 11. Testes de arquitetura distribuída (v1.3)

- **Contrato de eventos:** schema validation, versionamento, `correlation_id` propagado.
- **Outbox/Inbox:** "gravou e publicou" na mesma transação; dedup de reentregas.
- **Idempotência:** mesmo `event_id`/`task_id` não executa efeito 2×.
- **Resiliência:** retry com backoff, circuit breaker, DLQ isola inválidos.
- **Concorrência:** limites por tipo de tarefa; sem `PrefetchCount=1` global.
- **Carga:** benchmark real (tamanho msg, retenção, hardware, consumidores) — sem metas arbitrárias.
- **Integração .NET↔Python:** contrato HTTP das filas/API de IA; `model_version` presente.
- **Territorial:** atribuição só com evidência; `territory_confidence` declarada.
