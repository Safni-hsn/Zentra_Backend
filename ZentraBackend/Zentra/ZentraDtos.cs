using System.Text.Json.Serialization;

namespace ZentraBackend.Zentra;

public class ZentraResponse
{
    [JsonPropertyName("pagination")]
    public ZentraPagination Pagination { get; set; } = new();

    [JsonPropertyName("data")]
    public Dictionary<string, List<ZentraMetricBlock>> Data { get; set; } = new();
}

public class ZentraPagination
{
    [JsonPropertyName("per_page")] public int PerPage { get; set; }
    [JsonPropertyName("page_num")] public int PageNum { get; set; }
    [JsonPropertyName("next_url")] public string? NextUrl { get; set; }

    [JsonPropertyName("max_mrid")] public long MaxMrid { get; set; }
    [JsonPropertyName("page_start_mrid")] public long? PageStartMrid { get; set; }
    [JsonPropertyName("page_end_mrid")] public long? PageEndMrid { get; set; }
}

public class ZentraMetricBlock
{
    [JsonPropertyName("metadata")]
    public ZentraMetadata Metadata { get; set; } = new();

    [JsonPropertyName("readings")]
    public List<ZentraReading> Readings { get; set; } = new();
}

public class ZentraMetadata
{
    [JsonPropertyName("device_sn")] public string? DeviceSn { get; set; }
    [JsonPropertyName("port_number")] public int PortNumber { get; set; }
    [JsonPropertyName("units")] public string? Units { get; set; }
}

public class ZentraReading
{
    [JsonPropertyName("datetime")] public string DateTime { get; set; } = "";
    [JsonPropertyName("timestamp_utc")] public long TimestampUtc { get; set; }
    [JsonPropertyName("tz_offset")] public int TzOffset { get; set; }

    [JsonPropertyName("value")] public double Value { get; set; }
    [JsonPropertyName("precision")] public int Precision { get; set; }
    [JsonPropertyName("mrid")] public long Mrid { get; set; }

    [JsonPropertyName("error_flag")] public bool ErrorFlag { get; set; }
    [JsonPropertyName("error_description")] public string? ErrorDescription { get; set; }
}