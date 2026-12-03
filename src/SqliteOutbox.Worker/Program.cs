using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SqliteOutbox.Worker.Data;
using SqliteOutbox.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
Directory.CreateDirectory(dataDir);

var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = Path.Combine(dataDir, "outbox.db"),
    Cache = SqliteCacheMode.Shared
}.ToString();

builder.Services.AddDbContext<OutboxDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddHostedService<EventProducerWorker>();
builder.Services.AddHostedService<OutboxProcessorWorker>();

var host = builder.Build();

await DatabaseInitializer.InitializeAsync(host.Services);

await host.RunAsync();