using Microsoft.AspNetCore.Mvc;
using ZentraBackend.Services;

namespace ZentraBackend.Controllers;

[ApiController]
[Route("api/zentra")]
public class ZentraController : ControllerBase
{
    private readonly ZentraSyncService _sync;

    public ZentraController(ZentraSyncService sync)
    {
        _sync = sync;
    }

    // POST /api/zentra/sync-incremental?deviceSn=...&start=...&end=...
    [HttpPost("sync-incremental")]
    public async Task<IActionResult> SyncIncremental(
        [FromQuery] string deviceSn,
        [FromQuery] DateTimeOffset start,
        [FromQuery] DateTimeOffset end,
        CancellationToken ct)
    {
        var (inserted, newLastMrid) = await _sync.SyncIncrementalAsync(deviceSn, start, end, ct);
        return Ok(new { deviceSn, inserted, newLastMrid });
    }
}