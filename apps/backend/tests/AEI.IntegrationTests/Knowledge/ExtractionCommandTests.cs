using System.Security.Claims;
using AEI.Application.Knowledge.Commands;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Knowledge;

/// <summary>
/// RecordExtractionCommand — registo de extracções sobre versões de
/// documento (Admin|Operator, auditado). Pipeline completo.
/// </summary>
[Collection("AeiApi")]
public class ExtractionCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "extract@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private async Task<int> EnsureDocumentVersionAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var title = $"Doc Extract {Guid.NewGuid():N}";
        var version = await db.DocumentVersions.AsNoTracking()
            .Where(v => v.Document!.Title == title)
            .Select(v => v.Id)
            .FirstOrDefaultAsync();
        if (version != 0) return version;

        SetUser(scope.ServiceProvider, "Admin");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var document = await mediator.Send(new RegisterDocumentCommand(
            title, "lei", ContentHash: $"hash-{Guid.NewGuid():N}"));
        return document.Versions.Single().Id;
    }

    [Fact]
    public async Task Operator_Records_Extraction_On_Document_Version()
    {
        var versionId = await EnsureDocumentVersionAsync();

        int extractionId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var extraction = await mediator.Send(new RecordExtractionCommand(
                versionId, "ENTITIES",
                ResultJson: """{"entities":[{"name":"MPLA","type":"party"}]}""",
                ModelVersion: "aei-ner-v1"));
            extractionId = extraction.Id;
            Assert.True(extractionId > 0);
            Assert.Equal("entities", extraction.ExtractionType); // normalizado
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var stored = await db.Extractions.AsNoTracking()
            .SingleAsync(e => e.Id == extractionId);
        Assert.Equal(versionId, stored.DocumentVersionId);
        Assert.Equal("aei-ner-v1", stored.ModelVersion);
        Assert.Contains("MPLA", stored.ResultJson);
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        var versionId = await EnsureDocumentVersionAsync();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // Versão inexistente → 404; tipo vazio → 400.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RecordExtractionCommand(999999, "text")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordExtractionCommand(versionId, "  ")));

            // ResultJson inválido → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordExtractionCommand(
                    versionId, "tables", ResultJson: "{not json")));
        }
    }

    // Separado: IHttpContextAccessor é AsyncLocal.
    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RecordExtractionCommand(1, "text")));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RecordExtractionCommand(1, "text")));
        }
    }

    [Fact]
    public async Task Writes_Are_Audited()
    {
        var versionId = await EnsureDocumentVersionAsync();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new RecordExtractionCommand(
                versionId, "summary", ModelVersion: "aei-sum-v1"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "RecordExtractionCommand"
                && a.EntityType == "Extraction")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("extract@aei.test", audit.Actor);
    }
}
