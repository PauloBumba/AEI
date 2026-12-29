using System.Security.Claims;
using AEI.Application.Knowledge.Commands;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Knowledge;

/// <summary>
/// RegisterDataSourceCommand + UpdateDataSourceCommand +
/// SetSourceAccessPolicyCommand — gestão do catálogo de fontes e das
/// políticas de acesso (Admin|Operator, auditado). Pipeline completo.
/// </summary>
[Collection("AeiApi")]
public class SourceCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "catalog@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    [Fact]
    public async Task Admin_Registers_Updates_Source_And_Sets_Policy()
    {
        var name = $"Fonte Teste {Guid.NewGuid():N}";

        int sourceId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var source = await mediator.Send(new RegisterDataSourceCommand(
                name, "NEWS", "https://example.ao", "Fiável"));
            sourceId = source.Id;
            Assert.True(sourceId > 0);
        }

        using (var verify = NewScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
            var source = await db.DataSources.AsNoTracking()
                .SingleAsync(s => s.Id == sourceId);
            Assert.Equal(name, source.Name);
            Assert.Equal("news", source.Kind);
            Assert.True(source.Active);
        }

        // Update: desactiva + muda url; name/kind null → mantém.
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var ok = await mediator.Send(new UpdateDataSourceCommand(
                sourceId, Url: "https://new.example.ao", Active: false));
            Assert.True(ok);
        }

        // Política upsert: cria → actualiza na mesma fonte.
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new SetSourceAccessPolicyCommand(
                sourceId, "PUBLIC", "Site aberto"));
            await mediator.Send(new SetSourceAccessPolicyCommand(
                sourceId, "restricted", "Paywall — rever"));
        }

        using (var verify = NewScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
            var source = await db.DataSources.AsNoTracking()
                .SingleAsync(s => s.Id == sourceId);
            Assert.False(source.Active);
            Assert.Equal("https://new.example.ao", source.Url);
            Assert.Equal(name, source.Name); // null no update → mantém
            Assert.Equal("news", source.Kind);

            // UMA política por fonte — upsert, não duplicado.
            var policy = await db.SourceAccessPolicies.AsNoTracking()
                .SingleAsync(p => p.SourceId == sourceId);
            Assert.Equal("restricted", policy.Policy);
            Assert.Equal("Paywall — rever", policy.TermsNote);
            Assert.NotNull(policy.ReviewedAt);
        }
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        var name = $"Fonte Dup {Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            await mediator.Send(new RegisterDataSourceCommand(name, "official"));

            // Nome duplicado (case-insensitive) → 409.
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new RegisterDataSourceCommand(
                    name.ToUpperInvariant(), "news")));

            // Kind inválido / nome vazio → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterDataSourceCommand(
                    $"K {Guid.NewGuid():N}", "blog")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterDataSourceCommand("  ", "news")));

            // Update em fonte inexistente → 404.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new UpdateDataSourceCommand(999999, Active: false)));

            // Política: fonte inexistente → 404; policy inválida → 400.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new SetSourceAccessPolicyCommand(999999, "public")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new SetSourceAccessPolicyCommand(1, "maybe")));
        }
    }

    // Separado: IHttpContextAccessor é AsyncLocal — SetUser noutro
    // método contaminaria os scopes anónimos.
    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterDataSourceCommand(
                    $"Anon {Guid.NewGuid():N}", "news")));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new SetSourceAccessPolicyCommand(1, "public")));
        }
    }

    [Fact]
    public async Task Source_Writes_Are_Audited()
    {
        var name = $"Fonte Audit {Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new RegisterDataSourceCommand(name, "survey"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "RegisterDataSourceCommand"
                && a.EntityType == "DataSource")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("catalog@aei.test", audit.Actor);
    }
}
