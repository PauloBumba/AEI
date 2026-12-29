using AEI.Application.Common.Interfaces;
using AEI.Application.Signals.Contracts;
using AEI.Application.Signals.Ports;
using AEI.Domain.Entities;
using AEI.Domain.Signals;
using AEI.Infrastructure.Messaging.Consumers;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Messaging;

/// <summary>
/// Primeiro consumer real do AEI — ingestão `aei.social.raw.v1`.
/// Testa o núcleo ProcessAsync contra PostgreSQL real (sem broker):
/// persistência, dedup de negócio, idempotência Inbox, versão de
/// contrato e payload inválido.
/// </summary>
public sealed class SocialIngestConsumerTests : IAsyncLifetime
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
        services.AddScoped<DbContext>(p => p.GetRequiredService<AeiDbContext>());
        services.AddScoped<ISocialIngestionStore, SocialIngestionStore>();
        services.AddScoped<AEI.Application.Messaging.IPipelineTasks,
            AEI.Infrastructure.Messaging.NullPipelineTasks>();
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddScoped<SocialContentCollectedConsumer>();

        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.SocialPlatforms.AddRange(
            new SocialPlatform("facebook", "Facebook", "requires_credentials"),
            new SocialPlatform("x", "X", "requires_credentials"));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private SocialContentCollectedConsumer Consumer
        => _services.GetRequiredService<SocialContentCollectedConsumer>();

    private static SocialContentCollectedEnvelope Envelope(
        string platform = "facebook", string externalId = "fb-1001",
        string? contentHash = "hash-abc", string eventVersion = "1.0",
        string? eventId = null, DateTime? collectedAt = null) =>
        new()
        {
            EventId = eventId ?? Guid.NewGuid().ToString(),
            EventType = "SocialContent.Collected.v1",
            EventVersion = eventVersion,
            OccurredAt = DateTime.UtcNow,
            CorrelationId = Guid.NewGuid().ToString(),
            Payload = new SocialContentPayload
            {
                Platform = platform,
                ExternalContentId = externalId,
                ExternalAuthorId = "author-1",
                ContentType = "post",
                TextContent = "Publicação de teste sobre economia",
                PublishedAt = DateTime.UtcNow.AddHours(-2),
                CollectedAt = collectedAt ?? DateTime.UtcNow,
                OriginalUrl = "https://facebook.com/p/1001",
                Engagement = new EngagementPayload
                {
                    Likes = 10, Shares = 3, Comments = 2, Views = 500,
                },
                Language = "pt",
                SourceReference = "pagina-teste",
                ContentHash = contentHash,
            },
        };

    [Fact]
    public async Task Ingest_ValidEvent_Persists_Publication()
    {
        var collectedAt = DateTime.UtcNow.AddMinutes(-5);
        await Consumer.ProcessAsync(Envelope(collectedAt: collectedAt));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var pub = await db.SocialPublications.AsNoTracking()
            .Include(p => p.Platform)
            .SingleAsync();

        Assert.Equal("facebook", pub.Platform!.Code);
        Assert.Equal("fb-1001", pub.ExternalContentId);
        Assert.Equal("post", pub.ContentType);
        Assert.Equal("hash-abc", pub.ContentHash);
        Assert.Equal(10, pub.Likes);
        Assert.Equal(500, pub.Views);
        Assert.Equal("pagina-teste", pub.SourceReference);
        Assert.Equal(collectedAt, pub.CollectedAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Ingest_SameContentHash_DifferentEventId_Skips()
    {
        await Consumer.ProcessAsync(Envelope(externalId: "fb-dedup-1"));
        await Consumer.ProcessAsync(Envelope(externalId: "fb-dedup-2")); // mesmo hash

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var count = await db.SocialPublications.CountAsync(
            p => p.ContentHash == "hash-abc");
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Ingest_SameEventId_Redelivery_Skips_Via_Inbox()
    {
        var eventId = Guid.NewGuid().ToString();
        await Consumer.ProcessAsync(Envelope(externalId: "fb-inbox-1", eventId: eventId));
        await Consumer.ProcessAsync(Envelope(externalId: "fb-inbox-2", eventId: eventId));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var count = await db.SocialPublications.CountAsync(p =>
            p.ExternalContentId == "fb-inbox-1" || p.ExternalContentId == "fb-inbox-2");
        Assert.Equal(1, count);

        var processed = await db.ProcessedMessages.AsNoTracking()
            .CountAsync(m => m.Consumer == SocialContentCollectedConsumer.ConsumerName);
        Assert.True(processed >= 1);
    }

    [Fact]
    public async Task Ingest_UnknownPlatform_Skips_Without_Row()
    {
        await Consumer.ProcessAsync(Envelope(platform: "myspace", externalId: "ms-1"));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        Assert.False(await db.SocialPublications.AnyAsync(
            p => p.ExternalContentId == "ms-1"));
    }

    [Fact]
    public async Task Ingest_UnsupportedVersion_Skips_Without_Inbox_Mark()
    {
        var eventId = Guid.NewGuid();
        await Consumer.ProcessAsync(Envelope(
            externalId: "fb-v2", eventVersion: "2.0", eventId: eventId.ToString()));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        Assert.False(await db.SocialPublications.AnyAsync(p => p.ExternalContentId == "fb-v2"));
        Assert.False(await db.ProcessedMessages.AnyAsync(m => m.EventId == eventId));
    }

    [Fact]
    public async Task Ingest_MissingPayload_Skips()
    {
        var envelope = new SocialContentCollectedEnvelope
        {
            EventId = Guid.NewGuid().ToString(),
            EventType = "SocialContent.Collected.v1",
            EventVersion = "1.0",
            Payload = null,
        };
        await Consumer.ProcessAsync(envelope);

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        Assert.Equal(0, await db.SocialPublications.CountAsync());
    }

    [Fact]
    public async Task Inbox_ReleaseAsync_Allows_Reprocessing()
    {
        var eventId = Guid.NewGuid();
        var inbox = _services.GetRequiredService<IInboxStore>();

        Assert.True(await inbox.TryMarkProcessedAsync(
            eventId, SocialContentCollectedConsumer.ConsumerName));
        await inbox.ReleaseAsync(eventId, SocialContentCollectedConsumer.ConsumerName);
        Assert.True(await inbox.TryMarkProcessedAsync(
            eventId, SocialContentCollectedConsumer.ConsumerName));
    }
}
