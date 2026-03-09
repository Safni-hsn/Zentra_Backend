namespace ZentraBackend.Models;

public class Device
{
    public int Id { get; set; }
    public string DeviceSn { get; set; } = null!;

    // incremental sync state
    public long LastMridSynced { get; set; } = 0;
    public DateTimeOffset? LastSyncAt { get; set; }
}