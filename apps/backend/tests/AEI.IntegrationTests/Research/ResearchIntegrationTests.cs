using AEI.Application.Common.Interfaces;
using AEI.Application.Research.Commands;
using AEI.Application.Research.Ports;
using AEI.Application.Research.Queries;
using AEI.Domain.Electoral;
using AEI.Domain.Knowledge;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Research;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Research;

/// <summary>
/// Bounded context Research — pipeline do Research Desk contra
/// PostgreSQL real. IA é stubada (sem rede): o engine cai no caminho
/// determinístico — intenção estruturada (SQL) → evidência interna →
/// resposta honesta de "sem informação". A pesquisa web é um serviço
/// fake rotulado como não verificado.
/// </summary>
public sealed class ResearchIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(_postgres.GetConnectionString()));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(
            typeof(AskResearchQuestionCommand).Assembly));

        // IA e web stubadas — testes determinísticos, zero rede.
        services.AddSingleton<IAiGateway, StubAiGateway>();
        services.AddSingleton<IWebResearchService, StubWebResearch>();
        services.AddScoped<IResearchStore, ResearchStore>();
        services.AddScoped<IResearchAnswerEngine, ResearchAnswerEngine>();

        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private sealed class StubAiGateway : IAiGateway
    {
        public Task<(string? Text, string Provider)> CompleteAsync(
            string prompt, CancellationToken cancellationToken = default)
            => Task.FromResult<(string?, string)>((null, "none"));

        public Task<EmbedResult> EmbedAsync(string text, CancellationToken cancellationToken = default)
            => Task.FromResult(new EmbedResult(null, ""));
    }

    private sealed class StubWebResearch : IWebResearchService
    {
        public Task<IReadOnlyList<WebSourceDto>> SearchAsync(
            string question, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<WebSourceDto>>(
            [
                new WebSourceDto("Fonte de teste", "sumário de teste", "https://example.com/a"),
                new WebSourceDto("Outra fonte", "mais sumário", "https://example.org/b"),
            ]);
    }

    private static async Task SeedAsync(AeiDbContext db)
    {
        db.Provinces.AddRange(
            new Province("LUA", "Luanda", "Luanda", 8_000_000),
            new Province("BGU", "Benguela", "Benguela", 2_500_000));

        // Documento interno que casa com a pergunta RAG de teste.
        db.Documents.Add(new Document(
            "Programa eleitoral 2022 — síntese",
            DateTime.UtcNow.AddDays(-10),
            documentType: "lei",
            description: "Síntese do programa eleitoral apresentado pelos partidos " +
                         "às eleições de 2022, com propostas por área."));

        await db.SaveChangesAsync();
    }

    private IMediator Mediator => _services.GetRequiredService<IMediator>();

    [Fact]
    public async Task Ask_CountProvinces_ReturnsOfficial_Structured_Answer()
    {
        var result = await Mediator.Send(new AskResearchQuestionCommand(
            "Quantas províncias tem Angola?"));

        Assert.Equal("official", result.Verification.Status);
        Assert.Contains("2 províncias", result.Answer);
        Assert.Contains(result.Citations, c => c.Type == "Province");
        Assert.Equal("aei-structured-v1", result.ModelVersion);
    }

    [Fact]
    public async Task Ask_ProvinceCapital_Returns_Cited_Structured_Answer()
    {
        var result = await Mediator.Send(new AskResearchQuestionCommand(
            "Qual é a capital de Luanda?"));

        Assert.Contains("Luanda", result.Answer);
        Assert.Contains(result.Citations, c => c.Type == "Province");
    }

    [Fact]
    public async Task Ask_Persists_Session_Query_Answer_And_Citations()
    {
        var result = await Mediator.Send(new AskResearchQuestionCommand(
            "Quantas províncias tem Angola?", AnonymousId: "anon-test-1"));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();

        var session = await db.ResearchSessions.AsNoTracking()
            .Include(s => s.Queries).ThenInclude(q => q.Answer)
            .FirstOrDefaultAsync(s => s.Id == result.SessionId);
        Assert.NotNull(session);
        Assert.Equal("anon-test-1", session!.AnonymousId);

        var query = Assert.Single(session.Queries);
        Assert.Equal("Quantas províncias tem Angola?", query.Question);
        Assert.NotNull(query.Answer);
        Assert.Equal(result.AnswerId, query.Answer!.Id);
        Assert.Equal(result.Answer, query.Answer.Answer);
        Assert.Equal("aei-structured-v1", query.Answer.ModelVersion);

        var citations = await db.ResearchCitations.AsNoTracking()
            .Where(c => c.AnswerId == result.AnswerId).ToListAsync();
        Assert.NotEmpty(citations);
        Assert.All(citations, c => Assert.Equal("Province", c.TargetType));
    }

    [Fact]
    public async Task Ask_SameSession_Reuses_Conversation()
    {
        var first = await Mediator.Send(new AskResearchQuestionCommand(
            "Quantas províncias tem Angola?", AnonymousId: "anon-multi"));

        var second = await Mediator.Send(new AskResearchQuestionCommand(
            "E quais são os nomes?", AnonymousId: "anon-multi",
            SessionId: first.SessionId));

        Assert.Equal(first.SessionId, second.SessionId);

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var session = await db.ResearchSessions.AsNoTracking()
            .Include(s => s.Queries)
            .FirstAsync(s => s.Id == first.SessionId);
        Assert.Equal(2, session.Queries.Count);
        Assert.Contains(session.Queries, q => q.Question == "E quais são os nomes?");
    }

    [Fact]
    public async Task Ask_UnknownTopic_Answers_Honestly_And_Registers_Gap()
    {
        var result = await Mediator.Send(new AskResearchQuestionCommand(
            "O que é a fotossíntese quântica em Angola?"));

        Assert.StartsWith("Não encontrei informação", result.Answer);

        var gaps = await Mediator.Send(new GetResearchGapsQuery());
        Assert.Contains(gaps.Gaps, g => g.Question.Contains("fotossíntese"));
    }

    [Fact]
    public async Task Ask_MatchingDocument_Returns_Internal_Evidence()
    {
        var result = await Mediator.Send(new AskResearchQuestionCommand(
            "Fala-me do programa eleitoral"));

        Assert.Contains("documento", result.Answer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(result.Citations, c => c.Type == "Document");
        Assert.Equal("aei-rag-v1+internal", result.ModelVersion);
    }

    [Fact]
    public async Task Ask_TooShort_Throws_ArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Mediator.Send(new AskResearchQuestionCommand("oi")));
    }

    [Fact]
    public async Task SearchWeb_Returns_Unverified_Sources_With_Disclaimer()
    {
        var result = await Mediator.Send(new SearchWebQuery("notícias sobre Angola"));

        Assert.False(result.Verified);
        Assert.Contains("NÃO verificada", result.Disclaimer);
        Assert.Equal(2, result.Results.Count);
        Assert.Equal("https://example.com/a", result.Results[0].Url);
    }

    [Fact]
    public async Task SearchWeb_TooShort_Throws_ArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Mediator.Send(new SearchWebQuery("ab")));
    }
}
