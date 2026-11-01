# AEI — Pacote completo para começar (2026-10-31)

## Estrutura
- 01_codigo_infracontrol/ — InfraControl completo: backend .NET, frontend React, testes, Docker, CI, ADRs, docs, .git (linha de base) e node_modules do frontend.
- 02_documentos_aei/ — Auditoria de reutilização, registo por ficheiro (REUSE_LEDGER), inventário por módulo (REUSE_LEDGER_MODULOS), lista de 85 tarefas (AEI_TAREFAS), estado (IMPLEMENTATION_STATUS) e verificação real (VERIFICATION).
- 03_repositorio_git/ — Bundle Git verificado da linha de base. Recuperar: git clone infracontrol-baseline.bundle infracontrol

## Estado real
- Frontend: type check OK, build OK, 394/397 testes OK (1 ficheiro com OOM neste ambiente).
- Backend .NET: NÃO compilado nem testado (NuGet inacessível no ambiente de origem).
- AEI: NÃO implementado. Não há funcionalidade eleitoral nem repositório AEI.

## Para começar
1. Ler 02_documentos_aei/AEI_TAREFAS.md (secção Bloqueios) e IMPLEMENTATION_STATUS.md.
2. Resolver os bloqueios B1 (repositório AEI) e B3 (acesso ao NuGet).
3. Executar no backend: dotnet restore && dotnet build && dotnet test
4. Executar no frontend: cd 01_codigo_infracontrol/frontend/InfraControl.Web && npm test && npm run build

## Próxima tarefa exata
Criar o repositório AEI e importar BuildingBlocks (tarefa 1.4), depois renomear namespaces (1.5) e remover módulos de TI (1.6).
