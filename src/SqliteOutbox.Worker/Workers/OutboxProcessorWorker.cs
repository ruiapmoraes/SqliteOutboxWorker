using Microsoft.EntityFrameworkCore;
using SqliteOutbox.Worker.Data;
using SqliteOutbox.Worker.Entities;

namespace SqliteOutbox.Worker.Workers;

public class OutboxProcessorWorker(
    ILogger<OutboxProcessorWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    private const int MaxRetries = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OutboxDbContext>();

            var batch = await db.OutboxMessages
                .AsNoTracking()
                .Where(m => m.Status == MessageStatus.Pending && m.RetryCount < MaxRetries)
                .OrderBy(m => m.CreatedAt)
                .Take(20)
                .ToListAsync(stoppingToken);

            if (batch.Count == 0) 
                continue;

            foreach (var item in batch)
            {
                try
                {
                    await SimulateExternalDispatchAsync(item, stoppingToken);

                    await db.OutboxMessages
                        .Where(m => m.Id == item.Id)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(m => m.Status, MessageStatus.Processed)
                            .SetProperty(m => m.ProcessedAt, DateTime.UtcNow)
                            .SetProperty(m => m.LastError, (string?)null),
                            stoppingToken);

                    logger.LogInformation("[Processor] Evento {Id} enviado com sucesso.", item.Id);
                }
                catch (Exception ex)
                {
                    logger.LogWarning("[Processor] Falha no evento {Id}: {Error}", item.Id, ex.Message);

                    await db.OutboxMessages
                        .Where(m => m.Id == item.Id)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(m => m.RetryCount, m => m.RetryCount + 1)
                            .SetProperty(m => m.LastError, ex.Message)
                            .SetProperty(m => m.Status, m => m.RetryCount + 1 >= MaxRetries
                                ? MessageStatus.Failed
                                : MessageStatus.Pending),
                            stoppingToken);
                }
            }
        }
    }

    private static async Task SimulateExternalDispatchAsync(OutboxMessage item, CancellationToken ct)
    {
        await Task.Delay(150, ct);

        if (Random.Shared.Next(1, 6) == 1)
            throw new HttpRequestException("Timeout simulado ao chamar API externa.");
    }
}