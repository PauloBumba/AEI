# AEI — Angola Election Intelligence

> **Ponto de entrada do projeto.** Para a documentação atual, comece por [README.md](README.md) e [docs/product/PRODUCT_MASTER.md](docs/product/PRODUCT_MASTER.md).

## Objetivo do projeto

O AEI é uma **enciclopédia histórica, política e eleitoral de Angola**, com inteligência territorial e memória pública — plataforma pública de conhecimento, pesquisa e visualização de dados, com foco no **ciclo eleitoral de 2027**.

Três dimensões:

1. **Conhecer** — história de Angola, pessoas, partidos, instituições, acontecimentos.
2. **Investigar** — eleições, resultados, territórios, documentos, relações históricas.
3. **Compreender** — dados, painéis e IA para pesquisar e comparar com fontes verificáveis.

O primeiro produto é a **Central de Acompanhamento do Ciclo Eleitoral 2027** — operacional antes da campanha. O AEI **não produz previsões de vencedores** nem converte menções em redes sociais em intenção de voto.

Acesso: **portal público sem login**; **administração com login por convite**. Ver [spec](docs/product/FUNCTIONAL_SPECIFICATION.md) §2.

## Estado real

- **Código do AEI: não existe.** O repositório contém apenas documentação (ver `PROJECT_STATUS.md` e `docs/auditoria/AEI_PROJECT_AUDIT.md`).
- `codigo-base/` (InfraControl .NET/React) é **matéria-prima de referência** — não está neste clone (bloqueio B1) e não é produto.
- Fase atual: **consolidação documental e arquitetural** (pós-auditoria), antes de qualquer implementação.

## Estrutura do repositório

```
AEI.md                    # este ficheiro (entrada)
README.md                 # identidade, arquitetura, stack, roadmap
PROJECT_STATUS.md         # estado real por área
CHANGELOG.md              # histórico
docs/
  product/                # visão, especificação v1.2, módulo 2027, MVP, matriz de docs, plano de coleta
  data/                   # modelo de domínio oficial, dicionário de dados, estratégia geográfica
  architecture/           # arquitetura, arquitetura distribuída alvo
  adr/                    # decisões de arquitetura (0010 = modelo de domínio)
  api/                    # contratos conceituais de API
  governance/             # proveniência e validação de dados
  roadmap/                # roadmap por fases/entregas
  project-progress/       # registos datados
  auditoria/              # auditorias do projeto
documentacao/             # pacote original de trabalho (auditorias InfraControl)
```

## Documentos essenciais

- [Especificação funcional v1.2](docs/product/FUNCTIONAL_SPECIFICATION.md)
- [Módulo Eleições 2027](docs/product/ELECTION_2027_SPEC.md)
- [Modelo de domínio oficial](docs/data/DOMAIN_MODEL.md) · [Dicionário de dados](docs/data/DATA_DICTIONARY.md) · [Geografia](docs/data/GEOGRAPHY_STRATEGY.md)
- [Política de acesso](docs/product/ACCESS_CONTROL_POLICY.md) · [Governança de dados](docs/governance/DATA_GOVERNANCE.md)
- [ADRs](docs/adr/) · [Contratos de API](docs/api/API_CONTRACTS.md) · [Matriz de documentos](docs/product/DOCUMENTS_MATRIX.md)

## Histórico do pacote (InfraControl)

> Secção preservada para contexto. Os documentos referenciados **não estão neste clone** — ver bloqueio B1.

O pacote original (`documentacao/`, `codigo-base/`, `repositorio/`) continha uma auditoria de reutilização do projeto InfraControl (.NET + React) como matéria-prima técnica. Os resultados de verificação de 2026-10-31 (frontend compilava; backend falhava por NuGet inacessível) aplicam-se **ao InfraControl, não ao AEI**.

**Bloqueios herdados:** B1 pacote/repo incompleto · B3 NuGet · B5 fonte oficial de resultados (CNE) · B6 aprovação Meta (pós-MVP) · B7 consentimento/privacidade.

## Aviso de licença

O código do InfraControl (`codigo-base/`) é MIT, © 2026 Paulo Mário Valente Bumba — preservar o aviso ao reutilizar código.
