using Microsoft.EntityFrameworkCore;
using SqliteOutbox.Worker.Entities;

namespace SqliteOutbox.Worker.Data;

public class OutboxDbContext(DbContextOptions<OutboxDbContext> options) 
    : DbContext(options)
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.Status, e.CreatedAt })
                  .HasDatabaseName("IX_Outbox_Status_CreatedAt");

            entity.Property(e => e.EventType).IsRequired();
            entity.Property(e => e.Payload).IsRequired();            
            entity.Property(e => e.LastError).HasMaxLength(500);
        });
    }
}
