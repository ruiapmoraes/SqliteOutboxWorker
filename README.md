# SqliteOutboxWorker (.NET 11 + EF Core + SQLite)

A lightweight, resilient **Transactional Outbox** background service built with **.NET 11**, **Entity Framework Core**, and **SQLite**. 

This project demonstrates how to achieve reliable asynchronous event processing, retry policies, and concurrent read/write operations on a single node without the operational overhead of external message brokers or dedicated database servers.

---

## Architecture & Engineering Decisions

### 1. SQLite Concurrency & Durability (`PRAGMA` Tuning)
By default, SQLite locks the entire database file during write operations. To prevent `database is locked` exceptions while `EventProducerWorker` writes and `OutboxProcessorWorker` reads/updates simultaneously, the database is initialized with:
* **`PRAGMA journal_mode=WAL;` (Write-Ahead Logging):** Allows concurrent readers and a single writer to operate without blocking each other.
* **`PRAGMA synchronous=NORMAL;`:** Reduces disk sync overhead while remaining safe against application crashes in WAL mode.
* **`PRAGMA busy_timeout=5000;`:** Instructs SQLite to wait up to 5 seconds on transient lock contention before throwing an exception.

### 2. Sequential Primary Keys with `Guid.CreateVersion7()`
Traditional random UUIDs (`Guid.NewGuid()`) cause B-Tree index fragmentation on insert-heavy tables. Using time-ordered **UUIDv7** (`Guid.CreateVersion7()`) ensures monotonically increasing primary keys, keeping B-Tree page splits to a minimum and preserving natural chronological ordering.

### 3. Zero-Tracking Batch Updates (`ExecuteUpdateAsync`)
Instead of loading entities into EF Core's `ChangeTracker` to update message statuses:
* Pending messages are queried using `.AsNoTracking()` over a composite index (`IX_Outbox_Status_CreatedAt`).
* State transitions (`Pending` → `Processed` or `Failed`) and retry counters are executed directly in SQLite via `ExecuteUpdateAsync`, minimizing memory allocations and round-trips.

### 4. Modern Background Execution (`PeriodicTimer` & Scoped Lifetimes)
* Uses `PeriodicTimer` instead of `Task.Delay` to avoid timer drift and unhandled task cancellations.
* Injects `IServiceScopeFactory` into `BackgroundService` singletons to safely resolve scoped `OutboxDbContext` instances per execution tick.

---

## Project Structure

```text
SqliteOutboxWorker/
├── src/
│   └── SqliteOutbox.Worker/
│       ├── Data/
│       │   ├── DatabaseInitializer.cs   # Schema creation & SQLite PRAGMA configuration
│       │   └── OutboxDbContext.cs       # EF Core context & composite index mapping
│       ├── Entities/
│       │   └── OutboxMessage.cs         # Domain entity using Guid v7
│       ├── Workers/
│       │   ├── EventProducerWorker.cs   # Simulates incoming domain events (every 3s)
│       │   └── OutboxProcessorWorker.cs # Polls, dispatches, and handles retries (every 5s)
│       └── Program.cs                   # Host & DI setup
├── Dockerfile
└── README.md
```

---

## Getting Started

### Prerequisites
* [.NET 11 SDK](https://dotnet.microsoft.com/download)

### Run Locally
```bash
git clone https://github.com/ruiapmoraes/SqliteOutboxWorker.git
cd SqliteOutboxWorker
dotnet run --project src/SqliteOutbox.Worker
```

On startup, the application automatically creates the `data/outbox.db` file (along with `-wal` and `-shm` files) inside the output directory and begins enqueuing and processing simulated `OrderCreated` events, including randomized transient network failures to demonstrate the retry mechanism.

### Run with Docker
```bash
docker build -t sqlite-outbox-worker .
docker run --rm -v outbox_data:/app/data sqlite-outbox-worker
```

---

## When to Use This Pattern
* **Ideal for:** Edge/IoT gateways, local resilient queues, single-instance microservices, and desktop/daemon agents requiring guaranteed delivery when external APIs go offline.
* **Avoid when:** Scaling horizontally across multiple container replicas sharing a network volume (NFS/SMB), where SQLite file locking degrades performance and risks corruption.