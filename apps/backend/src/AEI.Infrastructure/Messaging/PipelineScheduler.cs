using AEI.Application.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// Scheduler das task queues batch (EVENT_DRIVEN_ARCHITECTURE §3):
/// `aei.analytics.aggregate` e `aei.predict.run` não têm producer
/// natural — são janelas temporais. Este hosted service verifica a
/// cada 15 min se cada tarefa está "devida" pelos intervalos
/// configurados e enfileira via IPipelineTasks (escopo por tick —
/// RabbitMqPipelineTasks é scoped).
///
/// Configuração:
///   Pipeline:AggregateIntervalHours  (default 24)
///   Pipeline:AggregateWindowHours    (default 24 — janela móvel [now-w, now))
///   Pipeline:PredictIntervalHours     (default 24)
///   Pipeline:ElectionYear             (default 2027)
///
/// Registado só quando Messaging está ligado (AddAeiMessaging) — sem
/// broker não há filas para alimentar. Primeira verificação corre no
/// arranque (última execução = MinValue → tudo devido).
/// </summary>
public sealed class PipelineScheduler(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<PipelineScheduler> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(15);

    private readonly TimeSpan _aggregateInterval = TimeSpan.FromHours(
        configuration.GetValue("Pipeline:AggregateIntervalHours", 24));
    private readonly TimeSpan _aggregateWindow = TimeSpan.FromHours(
        configuration.GetValue("Pipeline:AggregateWindowHours", 24));
    private readonly TimeSpan _predictInterval = TimeSpan.FromHours(
        configuration.GetValue("Pipeline:PredictIntervalHours", 24));
    private readonly int _electionYear =
        configuration.GetValue("Pipeline:ElectionYear", 2027);

    private DateTime _lastAggregate = DateTime.MinValue;
    private DateTime _lastPredict = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunScheduledTasksAsync(DateTime.UtcNow, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "PipelineScheduler: falha ao enfileirar tarefas");
            }

            try
            {
                await Task.Delay(CheckInterval, stoppingToken);
            }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>
    /// Verifica o que está devido e enfileira. Público para testes —
    /// `now` é injetado para controlo determinístico do tempo.
    /// </summary>
    public async Task RunScheduledTasksAsync(
        DateTime now, CancellationToken cancellationToken = default)
    {
        var aggregateDue = now - _lastAggregate >= _aggregateInterval;
        var predictDue = now - _lastPredict >= _predictInterval;
        if (!aggregateDue && !predictDue) return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var tasks = scope.ServiceProvider.GetRequiredService<IPipelineTasks>();

        if (aggregateDue)
        {
            var windowEnd = now;
            var windowStart = now - _aggregateWindow;
            await tasks.EnqueueAttentionAggregationAsync(
                windowStart, windowEnd, null, cancellationToken);
            _lastAggregate = now;
            logger.LogInformation(
                "PipelineScheduler: agregação [{Start:o},{End:o}) enfileirada",
                windowStart, windowEnd);
        }

        if (predictDue)
        {
            await tasks.EnqueuePredictionRunAsync(
                _electionYear, null, cancellationToken);
            _lastPredict = now;
            logger.LogInformation(
                "PipelineScheduler: predict.run ({Year}) enfileirado",
                _electionYear);
        }
    }
}
