using SqliteOutbox.Worker.Data;
using SqliteOutbox.Worker.Entities;

namespace SqliteOutbox.Worker.Workers;

public class EventProducerWorker(
    ILogger<EventProducerWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OutboxDbContext>();

            var message = new OutboxMessage
            {
                EventType = "OrderCreated",
                Payload = $$"""{"orderId":"{{Random.Shared.Next(1000, 9999)}}","amount":149.90}"""
            };

            db.OutboxMessages.Add(message);
            await db.SaveChangesAsync(stoppingToken);

            logger.LogInformation("[Producer] Evento enfileirado: {Id}", message.Id);
        }
    }
}