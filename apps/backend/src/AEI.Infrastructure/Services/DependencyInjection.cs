using AEI.Application.Common;
using AEI.Application.Common.Behaviors;
using AEI.Application.Common.Interfaces;
using AEI.Application.Electoral.Ports;
using AEI.Application.Identity;
using AEI.Application.Identity.Authentication;
using AEI.Application.Knowledge.Ports;
using AEI.Application.Predictions.Ports;
using AEI.Application.Research.Ports;
using AEI.Application.Signals.Ports;
using AEI.BuildingBlocks.Domain;
using AEI.Infrastructure.Auth;
using AEI.Infrastructure.Caching;
using AEI.Infrastructure.Messaging;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using AEI.Infrastructure.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.Infrastructure.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(connectionString));

        // DbContext genérico para os serviços de eventos (DomainEventService,
        // OutboxRepository, InboxStore) — servem qualquer contexto que modele
        // as entidades Outbox/ProcessedMessage.
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<AeiDbContext>());
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AeiDbContext>());

        // Identity foundation (ASP.NET Core Identity, chaves Guid —
        // mesmo padrão do InfraControl). Authentication scheme e endpoints
        // são configurados na Api.
        services.AddIdentityCore<AeiUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddDefaultTokenProviders()
            .AddEntityFrameworkStores<AeiDbContext>();

        // MediatR — pipeline CQRS + domain events. O scan cobre Application
        // (handlers) e Infrastructure (OutboxDispatchHandler open generic).
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AeiRoles).Assembly,
            typeof(DependencyInjection).Assembly));

        // Pipeline CQRS (padrão InfraControl) — ordem = execução:
        // Authorization → Caching → Transaction (mais interno, junto ao handler).
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CachingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        // AuditBehavior é o mais interno: a entrada de auditoria commita
        // atomicamente com as alterações do comando (TransactionBehavior).
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuditBehavior<,>));

        // Cache — in-memory por defeito; adapter Redis quando multi-instância.
        // (AddHttpContextAccessor fica na Api — dependência de ASP.NET Core.)
        services.AddSingleton<ICacheService, InMemoryCacheService>();

        services.Configure<BootstrapAdminOptions>(
            configuration.GetSection(BootstrapAdminOptions.SectionName));

        services.AddScoped<IIdentityAuthenticationService, IdentityAuthenticationService>();
        services.AddScoped<AEI.Application.Identity.Sessions.ISessionService, SessionService>();
        services.AddScoped<AEI.Application.Identity.Sessions.IActiveSessionReader, ActiveSessionReader>();
        services.Configure<AEI.Application.Identity.Sessions.SessionLifetimeOptions>(
            configuration.GetSection(AEI.Application.Identity.Sessions.SessionLifetimeOptions.SectionName));
        services.AddScoped<IAdminBootstrapper, AdminBootstrapper>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<AEI.Application.Identity.Ports.IUserInviteRepository, UserInviteRepository>();
        services.AddScoped<AEI.Application.Identity.Ports.IUserAccountDirectory, IdentityUserAccountDirectory>();
        services.AddScoped<AEI.Application.Identity.Ports.IUserAccountProvisioner, IdentityUserAccountProvisioner>();
        services.AddScoped<AEI.Application.Identity.Ports.IIdentityEmailSender, LoggingIdentityEmailSender>();

        // Electoral — repositórios de leitura (bounded context 1).
        services.AddScoped<IProvinceRepository, ProvinceRepository>();
        services.AddScoped<IElectionRepository, ElectionRepository>();
        services.AddScoped<IElectoralResultRepository, ElectoralResultRepository>();
        services.AddScoped<IPartyRepository, PartyRepository>();
        services.AddScoped<ICandidacyRepository, CandidacyRepository>();

        // Signals — repositórios de leitura (bounded context 2).
        services.AddScoped<ISocialPlatformRepository, SocialPlatformRepository>();
        services.AddScoped<IAttentionMetricRepository, AttentionMetricRepository>();
        services.AddScoped<ISocialPublicationRepository, SocialPublicationRepository>();
        services.AddScoped<IPipelineStatusRepository, PipelineStatusRepository>();
        services.AddScoped<IMonitorTargetRepository, MonitorTargetRepository>();
        services.AddScoped<ICollectionRunRepository, CollectionRunRepository>();

        // Research — Research Desk (CQRS): persistência, motor RAG,
        // gateway de IA e pesquisa web avulsa.
        services.AddScoped<IResearchStore, AEI.Infrastructure.Research.ResearchStore>();
        services.AddScoped<IResearchAnswerEngine, AEI.Infrastructure.Research.ResearchAnswerEngine>();
        services.AddScoped<IWebResearchService, AEI.Infrastructure.Research.WebResearchService>();
        services.AddScoped<IAiGateway, AiGatewayService>();

        // Predictions — leitura do modelo preditivo e sondagens (Entrega 8).
        services.AddScoped<IPredictionRepository, PredictionRepository>();
        services.AddScoped<IPollingRepository, PollingRepository>();

        // Knowledge — documentos/fontes/claims (leitura pública).
        services.AddScoped<AEI.Application.Knowledge.Ports.IDocumentRepository,
            DocumentRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.IDataSourceRepository,
            DataSourceRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.ISourceClaimRepository,
            SourceClaimRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.IExtractionRepository,
            ExtractionRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.IValidationRecordRepository,
            ValidationRecordRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.IDocumentSourceRepository,
            DocumentSourceRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.ISourceAccessPolicyRepository,
            SourceAccessPolicyRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.ISourceCollectionRepository,
            SourceCollectionRepository>();
        services.AddScoped<AEI.Application.Knowledge.Ports.ISourceUpdateHistoryRepository,
            SourceUpdateHistoryRepository>();

        // Territorial — geografia histórica (unidades/vigências/mappings).
        services.AddScoped<AEI.Application.Territorial.Ports.IGeographicUnitRepository,
            GeographicUnitRepository>();
        services.AddScoped<AEI.Application.Territorial.Ports.ITerritoryVersionRepository,
            TerritoryVersionRepository>();
        services.AddScoped<AEI.Application.Territorial.Ports.ITerritorialMappingRepository,
            TerritorialMappingRepository>();

        // Governance — auditoria/publicação/RBAC de domínio (leitura).
        services.AddScoped<AEI.Application.Governance.Ports.IAuditLogRepository,
            AuditLogRepository>();
        services.AddScoped<AEI.Application.Governance.Ports.IPublicationStatusRepository,
            PublicationStatusRepository>();
        services.AddScoped<AEI.Application.Governance.Ports.IRoleRepository,
            RoleRepository>();

        // People — núcleo identitário (pessoas/mandatos/coligações).
        services.AddScoped<AEI.Application.People.Ports.IPersonRepository,
            PersonRepository>();
        services.AddScoped<AEI.Application.People.Ports.IPartyHistoryRepository,
            PartyHistoryRepository>();
        services.AddScoped<AEI.Application.People.Ports.ICoalitionRepository,
            CoalitionRepository>();
        services.AddScoped<AEI.Application.People.Ports.IMandateRepository,
            MandateRepository>();
        services.AddScoped<AEI.Application.People.Ports.IPartyMembershipRepository,
            PartyMembershipRepository>();
        services.AddScoped<AEI.Application.People.Ports.IElectionCandidacyRepository,
            ElectionCandidacyRepository>();
        services.AddScoped<AEI.Application.People.Ports.IBiographySectionRepository,
            BiographySectionRepository>();
        services.AddScoped<AEI.Application.People.Ports.IPoliticalPositionRepository,
            PoliticalPositionRepository>();

        // Timeline — eventos/declarações/propostas/marcos eleitorais.
        services.AddScoped<AEI.Application.Timeline.Ports.IElectionCalendarRepository,
            ElectionCalendarRepository>();
        services.AddScoped<AEI.Application.Timeline.Ports.IPoliticalEventRepository,
            PoliticalEventRepository>();
        services.AddScoped<AEI.Application.Timeline.Ports.IPublicStatementRepository,
            PublicStatementRepository>();
        services.AddScoped<AEI.Application.Timeline.Ports.IProposalRepository,
            ProposalRepository>();

        // Outbox/Inbox — eventos de integração garantidos por transação.
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
        services.AddScoped<IDomainEventService, DomainEventService>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddScoped<IEventBus, LoggingEventBus>();
        services.AddScoped<OutboxDispatcher>();
        services.AddHostedService<OutboxDispatcherWorker>();

        // Task queues — nulo por defeito; RabbitMqPipelineTasks substitui
        // quando AddAeiMessaging está ligado (Messaging:Enabled + broker).
        // TEM de vir ANTES: o último registo ganha na resolução única.
        services.AddScoped<AEI.Application.Messaging.IPipelineTasks,
            AEI.Infrastructure.Messaging.NullPipelineTasks>();

        // MassTransit — RabbitMQ + Kafka rider, SÓ quando
        // Messaging:Enabled + connection strings (ver
        // MassTransitServiceCollectionExtensions). Sem config fica o
        // LoggingEventBus — testes e dev não precisam de broker.
        services.AddAeiMessaging(configuration);
        services.AddScoped<ISocialIngestionStore, SocialIngestionStore>();
        services.AddScoped<IPublicationValidationStore, PublicationValidationStore>();
        services.AddScoped<ITerritoryResolutionStore, TerritoryResolutionStore>();
        services.AddScoped<IAnalyticsStore, AnalyticsStore>();
        services.AddScoped<INlpAnalysisStore, NlpAnalysisStore>();
        services.AddScoped<IEmbedIndexStore, EmbedIndexStore>();
        services.AddScoped<IPredictRunStore, PredictRunStore>();
        services.AddScoped<PredictionBacktester>();

        return services;
    }
}
