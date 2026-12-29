using AEI.Application.Common.Interfaces;
using AEI.Application.Signals.Contracts;
using AEI.Infrastructure.Messaging.Consumers;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// Adapter MassTransit — RabbitMQ (task queues / publish de eventos de
/// domínio) + Kafka rider (ingestão `aei.social.*`). Só é ligado quando
/// `Messaging:Enabled=true` E as connection strings existem; caso
/// contrário fica o LoggingEventBus transitório — os testes de
/// integração não precisam de broker.
///
/// Configuração:
///   Messaging:Enabled = true
///   ConnectionStrings:RabbitMq = amqp://guest:guest@localhost:5672/
///   Kafka:BootstrapServers = localhost:9092
/// </summary>
public static class MassTransitServiceCollectionExtensions
{
    public const string SocialRawTopic = "aei.social.raw.v1";
    public const string SocialConsumerGroup = "aei-ingest-group";

    public static IServiceCollection AddAeiMessaging(
        this IServiceCollection services, IConfiguration configuration)
    {
        var enabled = configuration.GetValue<bool>("Messaging:Enabled");
        var rabbitMq = configuration.GetConnectionString("RabbitMq")
            ?? configuration["Messaging:RabbitMq"];
        var kafka = configuration["Kafka:BootstrapServers"]
            ?? configuration["Messaging:KafkaBootstrapServers"];

        if (!enabled || string.IsNullOrWhiteSpace(rabbitMq))
            return services; // LoggingEventBus (transitório) mantém-se

        services.AddMassTransit(x =>
        {
            // SerialConsumerDefinition: ConcurrentMessageLimit=1 —
            // dedup check-then-insert exige processamento serial por
            // fila (ver SerialConsumerDefinition).
            x.AddConsumer<PublicationValidateConsumer,
                SerialConsumerDefinition<PublicationValidateConsumer>>();
            x.AddConsumer<TerritoryResolveConsumer,
                SerialConsumerDefinition<TerritoryResolveConsumer>>();
            x.AddConsumer<AnalyticsAggregateConsumer,
                SerialConsumerDefinition<AnalyticsAggregateConsumer>>();
            x.AddConsumer<NlpAnalysisConsumer,
                SerialConsumerDefinition<NlpAnalysisConsumer>>();
            x.AddConsumer<EmbedIndexConsumer,
                SerialConsumerDefinition<EmbedIndexConsumer>>();
            x.AddConsumer<PredictRunConsumer,
                SerialConsumerDefinition<PredictRunConsumer>>();

            // Kafka rider — ingestão: coletores Python → aei.social.raw.v1.
            // Só se Kafka estiver configurado; sem ele não há consumer.
            if (!string.IsNullOrWhiteSpace(kafka))
            {
                x.AddRider(rider =>
                {
                    rider.AddConsumer<SocialContentCollectedConsumer>();
                    rider.UsingKafka((ctx, k) =>
                    {
                        k.Host(kafka);
                        k.TopicEndpoint<SocialContentCollectedEnvelope>(
                            SocialRawTopic, SocialConsumerGroup,
                            e => e.ConfigureConsumer<SocialContentCollectedConsumer>(ctx));
                    });
                });
            }

            // RabbitMQ — task queues + publish de eventos de domínio
            // (IEventBus). Filas de tarefas entram com os respetivos
            // consumers (ver EVENT_DRIVEN_ARCHITECTURE §3).
            x.UsingRabbitMq((ctx, cfg) =>
            {
                cfg.Host(new Uri(rabbitMq));

                // aei.ingest.validate — triagem automática de
                // publicações ingeridas. DeadLetterFilter (fora do
                // retry) envia envenenadas para aei.dlq.<fila> (§4).
                // Intervalos de retry configuráveis
                // (Messaging:TaskRetryIntervals = "1000,5000,15000" em ms;
                // testes encurtam para não esperar ~21s no caminho DLQ).
                var retry = (configuration["Messaging:TaskRetryIntervals"] ?? "1000,5000,15000")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(int.Parse).ToArray();

                // Pipeline comum a todas as task queues (§3/§4):
                // DeadLetterFilter no pipe do ENDPOINT, ANTES do retry
                // → middleware mais externo, só vê a falha depois dos
                // retries esgotados. Fora do UseConsumeFilter porque
                // esse se aplica ao pipe do consumer (por dentro do
                // retry → DLQ prematura).
                void ConfigureTaskQueue(IReceiveEndpointConfigurator e)
                {
                    var deadLetter = ctx.GetService<DeadLetterFilter>();
                    if (deadLetter != null)
                        e.UseFilter(deadLetter);
                    e.UseMessageRetry(r => r.Intervals(retry));
                }

                cfg.ReceiveEndpoint(AEI.Application.Messaging.TaskQueues.IngestValidate, e =>
                {
                    ConfigureTaskQueue(e);
                    e.ConfigureConsumer<PublicationValidateConsumer>(ctx);
                });

                cfg.ReceiveEndpoint(AEI.Application.Messaging.TaskQueues.TerritoryResolve, e =>
                {
                    ConfigureTaskQueue(e);
                    e.ConfigureConsumer<TerritoryResolveConsumer>(ctx);
                });

                cfg.ReceiveEndpoint(AEI.Application.Messaging.TaskQueues.AnalyticsAggregate, e =>
                {
                    ConfigureTaskQueue(e);
                    e.ConfigureConsumer<AnalyticsAggregateConsumer>(ctx);
                });

                // aei.nlp.* — mesmo consumer nas três filas; o
                // AnalysisType da task determina a análise (§3).
                foreach (var nlpQueue in new[]
                {
                    AEI.Application.Messaging.TaskQueues.NlpEntities,
                    AEI.Application.Messaging.TaskQueues.NlpSentiment,
                    AEI.Application.Messaging.TaskQueues.NlpTopics,
                })
                {
                    cfg.ReceiveEndpoint(nlpQueue, e =>
                    {
                        ConfigureTaskQueue(e);
                        e.ConfigureConsumer<NlpAnalysisConsumer>(ctx);
                    });
                }

                // aei.embed.index — embeddings semânticos (Worker IA).
                cfg.ReceiveEndpoint(AEI.Application.Messaging.TaskQueues.EmbedIndex, e =>
                {
                    ConfigureTaskQueue(e);
                    e.ConfigureConsumer<EmbedIndexConsumer>(ctx);
                });

                // aei.predict.run — execução do modelo preditivo
                // (Worker analytics; trigger periódico = scheduler futuro).
                cfg.ReceiveEndpoint(AEI.Application.Messaging.TaskQueues.PredictRun, e =>
                {
                    ConfigureTaskQueue(e);
                    e.ConfigureConsumer<PredictRunConsumer>(ctx);
                });
            });
        });

        // Adapter do IEventBus — substitui o LoggingEventBus (último
        // registo ganha na resolução de serviço único).
        services.AddScoped<IEventBus, MassTransitEventBus>();

        // DeadLetterFilter — instância resolvida em tempo de
        // configuração via IRegistrationContext.GetService.
        services.AddSingleton<DeadLetterFilter>();

        // Filas DLQ declaradas no arranque — sem isto o publish
        // `queue:aei.dlq.*` do DeadLetterFilter é descartado em silêncio.
        services.AddHostedService<DeadLetterQueueBootstrap>();

        // Scheduler das task queues batch (analytics.aggregate +
        // predict.run) — sem broker não há filas para alimentar.
        services.AddHostedService<PipelineScheduler>();

        // Task queues reais — substitui o NullPipelineTasks.
        services.AddScoped<AEI.Application.Messaging.IPipelineTasks,
            RabbitMqPipelineTasks>();

        return services;
    }
}
