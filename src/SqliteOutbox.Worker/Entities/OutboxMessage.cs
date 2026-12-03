namespace SqliteOutbox.Worker.Entities;

public enum MessageStatus 
{
    Pending = 0,
    Processed = 1,
    Failed = 2
}
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public MessageStatus Status { get; set; } = MessageStatus.Pending;
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
