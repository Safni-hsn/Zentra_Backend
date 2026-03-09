using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace ZentraBackend.Zentra;

public class ZentraClient
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly string _token;
    private static readonly SemaphoreSlim _rateLock = new(1, 1);
private static DateTimeOffset _lastCallUtc = DateTimeOffset.MinValue;

private static int? TryParseLockoutSeconds(string body)
{
    // body example:
    // {"detail":"Exceeded request limit of 1 call per 60 seconds. Lock out expires in 37 seconds."}

    var m = Regex.Match(body, @"expires in\s+(\d+)\s+seconds", RegexOptions.IgnoreCase);
    if (m.Success && int.TryParse(m.Groups[1].Value, out var secs))
        return secs;

    return null;
}

    public ZentraClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _baseUrl = config["Zentra:BaseUrl"] ?? "https://zentracloud.com";
        _token = config["Zentra:Token"] ?? "";

        if (string.IsNullOrWhiteSpace(_token))
            throw new InvalidOperationException("Zentra token is missing. Set Zentra:Token in appsettings.json");
    }

    private void ApplyAuthHeader(HttpRequestMessage req)
    {
        var t = _token.Trim();

        if (t.StartsWith("Token ", StringComparison.OrdinalIgnoreCase))
            req.Headers.Authorization = new AuthenticationHeaderValue("Token", t.Substring(6).Trim());
        else if (t.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", t.Substring(7).Trim());
        else
            req.Headers.Authorization = new AuthenticationHeaderValue("Token", t);

        // ✅ debug (temporary)
        Console.WriteLine($"[ZentraClient] Auth: {req.Headers.Authorization?.Scheme} ***");
    }

    public async Task<ZentraResponse> GetReadingsAsync(
        string deviceSn,
        DateTimeOffset start,
        DateTimeOffset end,
        long startMrid,
        int perPage = 1000,
        int pageNum = 1,
        CancellationToken ct = default)
    {
        var url =
            $"{_baseUrl}/api/v3/get_readings/?" +
            $"device_sn={Uri.EscapeDataString(deviceSn)}" +
            $"&start_date={Uri.EscapeDataString(start.ToString("yyyy-MM-dd HH:mm"))}" +
            $"&end_date={Uri.EscapeDataString(end.ToString("yyyy-MM-dd HH:mm"))}" +
            $"&output_format=json" +
            $"&per_page={perPage}" +
            $"&page_num={pageNum}" +
            $"&sort_by=ascending" +
            $"&start_mrid={startMrid}";

        using var req = new HttpRequestMessage(HttpMethod.Get, url);
ApplyAuthHeader(req);
req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

await _rateLock.WaitAsync(ct);
try
{
    // Enforce at least 60 seconds between requests
    var now = DateTimeOffset.UtcNow;
    var elapsed = now - _lastCallUtc;
    var minGap = TimeSpan.FromSeconds(60);

    if (_lastCallUtc != DateTimeOffset.MinValue && elapsed < minGap)
    {
        var wait = minGap - elapsed;
        await Task.Delay(wait, ct);
    }

    using var res = await _http.SendAsync(req, ct);
    _lastCallUtc = DateTimeOffset.UtcNow;

    if ((int)res.StatusCode == 429)
    {
        var body = await res.Content.ReadAsStringAsync(ct);

        var lockSecs = TryParseLockoutSeconds(body) ?? 60;
        await Task.Delay(TimeSpan.FromSeconds(lockSecs + 2), ct);

        // retry once after lockout
        using var retryReq = new HttpRequestMessage(HttpMethod.Get, url);
        ApplyAuthHeader(retryReq);
        retryReq.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var retryRes = await _http.SendAsync(retryReq, ct);
        _lastCallUtc = DateTimeOffset.UtcNow;

        if (!retryRes.IsSuccessStatusCode)
        {
            var retryBody = await retryRes.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"Zentra request failed after retry: {(int)retryRes.StatusCode} {retryRes.StatusCode}. Body: {retryBody}");
        }

        var retryJson = await retryRes.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<ZentraResponse>(
            retryJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        ) ?? new ZentraResponse();
    }

    if (!res.IsSuccessStatusCode)
    {
        var body = await res.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            $"Zentra request failed: {(int)res.StatusCode} {res.StatusCode}. Body: {body}");
    }

    var json = await res.Content.ReadAsStringAsync(ct);
    return JsonSerializer.Deserialize<ZentraResponse>(
        json,
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
    ) ?? new ZentraResponse();
}
finally
{
    _rateLock.Release();
}
    }
}