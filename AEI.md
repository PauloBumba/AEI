# AEI — Angola Election Intelligence

## Objetivo do projeto

O AEI é um sistema de **inteligência artificial para prever os resultados das eleições em Angola**, com base na informação que circula nas redes sociais (Facebook, WhatsApp, X/Twitter, etc.).

Em termos práticos, o projeto pretende:

1. **Recolher** dados públicos de redes sociais sobre temas políticos e eleitorais em Angola.
2. **Processar** esse conteúdo (texto, menções, sentimento, alcance) com modelos de IA.
3. **Produzir** estimativas e análises sobre intenção de voto, narrativa dominante e dinâmicas de campanha — útil para jornalistas, académicos, ONGs e observadores eleitorais.

O código em `codigo-base/` (InfraControl) é apenas **matéria-prima técnica** — um sistema .NET/React que serve de referência para reutilização seletiva de componentes (autenticação, API, dashboards). **Não contém nenhuma funcionalidade eleitoral nem de IA.**

## O que é o AEI

O AEI (Angola Election Intelligence) é o projeto destinado a organizar e desenvolver capacidades de inteligência eleitoral sobre Angola. A pasta de trabalho atual reúne documentos de auditoria e planejamento, material de origem do InfraControl e um bundle Git de referência; isso não significa que essas partes já estejam integradas num produto AEI.

Até à última verificação documentada, em 2026-10-31, o domínio eleitoral e as funcionalidades do AEI ainda não tinham sido implementados. O código em `codigo-base/` é matéria-prima e referência, não deve ser confundido com uma aplicação eleitoral pronta.

## Estado real

Resultados copiados de [VERIFICATION_2026-10-31.md](documentacao/VERIFICATION_2026-10-31.md). Não foram reexecutados nesta atualização documental.

- **Frontend:** `tsc -b` terminou com exit 0; `vite build` terminou com exit 0 em 15,27 s.
- **Vitest:** 64/65 ficheiros passaram; 394/397 testes passaram. `OperationsCenterPage.test.tsx` teve o worker abortado por OOM; três testes não foram executados. O processo demorou 212 s e a causa não foi confirmada.
- **Backend:** `dotnet restore` falhou com NU1301 porque `api.nuget.org` não estava acessível. Build, testes unitários, testes de integração e testes de arquitetura não foram executados.
- **AEI:** não implementado; não havia código copiado para um repositório AEI nem funcionalidade eleitoral.

## Mapa da pasta

> **Atenção:** neste clone do repositório, `codigo-base/`, `repositorio/` e a maioria dos documentos de `documentacao/` **ainda não foram enviados** — só existem `AEI.md` e este índice. O mapa abaixo descreve a estrutura pretendida; ver bloqueios B1/B2 em [AEI_TAREFAS.md](documentacao/AEI_TAREFAS.md).

- `codigo-base/` — código de origem do InfraControl: backend .NET, frontend React, testes, Docker, CI e documentação própria. Serve como material de análise e reutilização seletiva.
- `documentacao/` — auditoria, ledgers de reutilização, tarefas, estado, verificações e arquivo histórico do guia de entrada.
- `repositorio/` — bundle Git de referência da linha de base. O guia anterior indicava recuperá-lo com `git clone infracontrol-baseline.bundle infracontrol`.
- `AEI.md` — ponto de entrada principal deste pacote.

## Como começar

Execute os comandos na pasta indicada. Eles são os comandos de validação descritos nos documentos existentes; dependem de SDKs, acesso a pacotes e serviços adequados.

**Backend:**

```bash
cd codigo-base
dotnet restore && dotnet build && dotnet test
```

**Frontend:**

```bash
cd codigo-base/frontend/InfraControl.Web
npm ci
npm test
npm run build
```

Para repetir especificamente as verificações registradas em 2026-10-31:

```bash
npx tsc -b
npx vite build
npx vitest run
```

## Bloqueios atuais

Os bloqueios e responsáveis abaixo foram copiados de [AEI_TAREFAS.md](documentacao/AEI_TAREFAS.md):

| ID | Bloqueio | Tarefas afetadas | Responsável |
|---|---|---|---|
| B1 | Repositório AEI não enviado | 0.4, 1.4 | Paulo |
| B2 | Git original do InfraControl não enviado | 0.5 | Paulo |
| B3 | NuGet inacessível | 1.2, 1.14 e tudo que depende de compilar o backend | Paulo (liberar rede ou enviar cache offline) |
| B4 | Decisão de modelos de IA | 0.7, 6.1, 6.2 | Paulo |
| B5 | Fonte oficial dos dados eleitorais | 2.3, 2.7 | Paulo |
| B6 | Aprovação Meta para Facebook | 4.3 | Paulo |
| B7 | Política de consentimento | 0.8, 8.2 | Paulo |

## Próxima tarefa exata

> Nota: o apontamento abaixo é **histórico** (plano de reutilização do InfraControl) e os documentos citados ainda não estão neste repositório. Com o objetivo do AEI agora esclarecido (previsão eleitoral por IA a partir de redes sociais), a sequência real deve ser redefinida — ver secção "Rumo do projeto" abaixo.

Copiada de [IMPLEMENTATION_STATUS.md](documentacao/IMPLEMENTATION_STATUS.md):

> 1. Proprietário: enviar o repositório AEI (com `.git`) e o repositório Git do InfraControl.
> 2. Liberar `api.nuget.org` no ambiente, ou fornecer pacotes offline.
> 3. Então: `git clone` do AEI para `/home/claude/aei`, criar branch `integracao/infracontrol-building-blocks`, copiar **apenas** os 7 ficheiros de `BuildingBlocks` (zero dependências, marcados "Copiar" em `REUSE_LEDGER.md`), registar cada cópia no ledger, rodar `dotnet build` e `dotnet test` no projeto de testes correspondente e registar o resultado real.

O guia v1 também propunha criar o repositório, importar BuildingBlocks (tarefa 1.4), renomear namespaces (1.5) e remover módulos de TI (1.6). Esse apontamento é histórico; para a sequência atual, use a tarefa copiada do estado de implementação acima.

## Rumo do projeto

Com o objetivo esclarecido — **prever resultados eleitorais em Angola usando IA sobre dados de redes sociais** — a linha de trabalho real do AEI passa a ser:

1. **Definir o produto**: que previsão se quer emitir (intenção de voto por partido? comparecimento? regiões?), para que audiência e com que periodicidade.
2. **Fontes de dados**: levantamento das APIs/rede disponíveis em Angola (Meta/Facebook, X, TikTok, WhatsApp é fechado — avaliar alternativas), respeitando os termos de uso e a legislação angolana.
3. **Pipeline de dados**: recolha → limpeza → anonimização → armazenamento.
4. **Modelos de IA**: análise de sentimento, tópicos e propagação de narrativas; eventualmente modelos preditivos de intenção de voto.
5. **Validação**: calibrar previsões contra resultados eleitorais oficiais (fonte a definir — bloqueio B5).
6. **Produto**: interface de visualização (o frontend React do InfraControl pode servir de base, mas só depois de validado).

Isto **substitui** a sequência antiga de "copiar BuildingBlocks do InfraControl", que era preparação técnica sem ligação direta ao objetivo de IA. A reutilização do código-base passa a ser uma decisão de implementação, não o próximo passo.

Questões em aberto que precisam de decisão (Paulo): fontes oficiais de dados eleitorais (B5), aprovação Meta (B6), política de consentimento/privacidade (B7), modelos de IA (B4).

## Documentação

- [README.md](README.md) — identidade do projeto, arquitetura e stack propostas
- [PROJECT_STATUS.md](PROJECT_STATUS.md) — estado real do projeto por área
- [CHANGELOG.md](CHANGELOG.md) — histórico de alterações
- [docs/architecture/](docs/architecture/) — arquitetura proposta
- [docs/adr/](docs/adr/) — decisões de arquitetura
- [docs/roadmap/](docs/roadmap/) — roadmap por fases
- [docs/project-progress/](docs/project-progress/) — registos datados de progresso
- [Índice dos documentos](documentacao/README.md)
- [Auditoria de reutilização](documentacao/AEI_AUDITORIA_REUTILIZACAO.md)
- [Lista de tarefas do AEI](documentacao/AEI_TAREFAS.md)
- [Estado de implementação](documentacao/IMPLEMENTATION_STATUS.md)
- [Ledger de reutilização por ficheiro](documentacao/REUSE_LEDGER.md)
- [Inventário de reutilização por módulo](documentacao/REUSE_LEDGER_MODULOS.md)
- [Verificação real de 2026-10-31](documentacao/VERIFICATION_2026-10-31.md)
- [Guia de entrada arquivado — versão 1](documentacao/arquivo/LEIA-ME_PRIMEIRO_v1.md)

## Aviso de licença

O código em `codigo-base/` é MIT, © 2026 Paulo Mário Valente Bumba. Consulte o ficheiro `codigo-base/LICENSE` e preserve o aviso ao reutilizar código.
