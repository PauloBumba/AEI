using System.Security.Claims;
using AEI.Application.Knowledge.Commands;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Knowledge;

/// <summary>
/// RegisterDocumentCommand + AddDocumentVersionCommand — ingestão
/// documental write-side (Admin|Operator, auditado). Prova o fixup de
/// FK: a v1 é criada antes do Id do documento existir e tem de ficar
/// ligada ao documento real após o commit.
/// </summary>
[Collection("AeiApi")]
public class RegisterDocumentCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "docs@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    [Fact]
    public async Task Admin_Registers_Document_With_V1_And_Can_Add_Versions()
    {
        var title = $"Programa Teste {Guid.NewGuid():N}";

        int documentId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var document = await mediator.Send(new RegisterDocumentCommand(
                title, "Programa", "Programa eleitoral de teste",
                StorageReference: "minio://docs/teste.pdf", ContentHash: "hash-v1"));
            documentId = document.Id;
            Assert.True(documentId > 0);
        }

        using (var verify = NewScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
            var document = await db.Documents.AsNoTracking()
                .Include(d => d.Versions)
                .SingleAsync(d => d.Id == documentId);
            Assert.Equal(title, document.Title);
            Assert.Equal("programa", document.DocumentType); // normalizado

            // A v1 ficou ligada ao documento REAL — fixup de FK provado.
            var v1 = Assert.Single(document.Versions);
            Assert.Equal(documentId, v1.DocumentId);
            Assert.Equal(1, v1.Version);
            Assert.Equal("hash-v1", v1.ContentHash);
        }

        // Nova versão → v2 com hash diferente.
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var v2 = await mediator.Send(new AddDocumentVersionCommand(
                documentId, "minio://docs/teste-v2.pdf", "hash-v2"));
            Assert.Equal(2, v2.Version);
            Assert.True(v2.Id > 0);
        }

        using (var verify = NewScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
            var versions = await db.DocumentVersions.AsNoTracking()
                .Where(v => v.DocumentId == documentId)
                .OrderBy(v => v.Version).ToListAsync();
            Assert.Equal([1, 2], versions.Select(v => v.Version).ToList());
        }
    }

    [Fact]
    public async Task Validation_Errors_And_Auth_Are_Enforced()
    {
        // Título vazio / fonte inexistente / documento inexistente.
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterDocumentCommand("   ")));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterDocumentCommand(
                    $"Doc {Guid.NewGuid():N}", SourceId: 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new AddDocumentVersionCommand(999999)));
        }

        // ContentHash idêntico ao da última versão → 409.
        var title = $"Doc Hash {Guid.NewGuid():N}";
        int documentId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            documentId = (await mediator.Send(new RegisterDocumentCommand(
                title, ContentHash: "mesmo-hash"))).Id;

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new AddDocumentVersionCommand(
                    documentId, ContentHash: "mesmo-hash")));
        }
    }

    // Separado: IHttpContextAccessor é AsyncLocal — um SetUser neste
    // método contaminaria os scopes seguintes (contexto async partilhado).
    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        var title = $"Doc Auth {Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterDocumentCommand(title)));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new AddDocumentVersionCommand(1)));
        }
    }

    [Fact]
    public async Task Document_Writes_Are_Audited()
    {
        var title = $"Doc Audit {Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new RegisterDocumentCommand(title, "lei"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "RegisterDocumentCommand"
                && a.EntityType == "Document")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("docs@aei.test", audit.Actor);
    }
}
