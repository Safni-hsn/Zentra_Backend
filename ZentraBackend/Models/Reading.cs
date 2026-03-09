namespace ZentraBackend.Models;

public class Reading
{
    public long Id { get; set; }              // local DB PK
    public string DeviceSn { get; set; } = null!;
    public string Metric { get; set; } = null!; // e.g., "Air Temperature"
    public int PortNumber { get; set; }         // helps when multiple sensors
    public string Units { get; set; } = "";

    public DateTimeOffset DateTime { get; set; } // from API "datetime"
    public double Value { get; set; }
    public int Precision { get; set; }
    public long Mrid { get; set; }              // Zentra record id
    public bool ErrorFlag { get; set; }
    public string? ErrorDescription { get; set; }
}