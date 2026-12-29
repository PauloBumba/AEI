# ADR-001: Backend AEI em Clean Architecture + DDD + CQRS (padrão InfraControl)

- **Estado**: aceite
- **Data**: 2026-12-22

## Contexto

O backend legado (`apps/backend/AEI.Api`) é um monólito minimal-API com
domínio anémico e lógica concentrada em `Program.cs`/`ResearchEndpoints.cs`.
O utilizador decidiu reinventar a plataforma seguindo a arquitectura do
projecto InfraControl (referência realizada: separação por camadas,
ficheiros reutilizáveis, BuildingBlocks partilhado).

## Decisão

Novo backend em `apps/backend/` com solution `AEI.sln`:

```
src/AEI.BuildingBlocks   ApiResponse, BaseCommand/BaseQuery, ICommand/IQuery,
                         IAuthorizedRequest, ICurrentUserContext, IDomainEvent,
                         IRepository/IUnitOfWork
src/AEI.Domain           entidades de domínio por bounded context (a preencher)
src/AEI.Application      slices por módulo: Commands/Queries/Ports/Handlers (MediatR)
src/AEI.Infrastructure   AeiDbContext, Auth (AeiUser IdentityUser<Guid>),
                         repositórios, DI (AddInfrastructure)
src/AEI.Api              controllers finos → serviços/mediator → envelope ApiResponse
tests/AEI.IntegrationTests  SOMENTE testes de integração (xunit + Testcontainers
                         PostgreSQL + WebApplicationFactory)
```

Regras adoptadas do InfraControl:

- `BaseCommand`/`BaseQuery` em vez de `IRequest`/`IQuery` crus
- `ApiResponse<T>` envelope (`isSuccess`/`data`/`errors`, erros pt-BR)
- `GlobalExceptionHandler`: ArgumentException→400, KeyNotFound→404,
  UnauthorizedAccess→401, InvalidOperation→409
- ASP.NET Core Identity com `IdentityUser<Guid>` + roles (Admin/Operator/Viewer)
- Cookie auth `IdentityConstants.ApplicationScheme` (HttpOnly, sliding)
- Bootstrap de admin via configuração (`AEI:Admin:*`), idempotente
- Testes: apenas `AEI.IntegrationTests` (descartados Unit/Architecture tests)

## Consequências

- O `apps/backend/AEI.Api` legado continua a correr em paralelo até à
  migração completa dos bounded contexts (dados e schema preservados).
- Identity tables (`AspNetUsers` etc.) são criadas por `EnsureCreated` até ao
  primeiro contexto trazer migrations EF formais.
- Testes de integração requerem Docker; `TESTCONTAINERS_RYUK_DISABLED=true`
  é necessário neste ambiente (Docker Hub exige auth para o ryuk).
- Backup pré-migração: `/home/bumba/backups/aei_code_20261222_115714.tar.gz`
  + `aei_db_20261222_115712.dump`.
