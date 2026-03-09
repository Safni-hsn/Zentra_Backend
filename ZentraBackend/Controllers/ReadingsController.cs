using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZentraBackend.Data;

namespace ZentraBackend.Controllers;

[ApiController]
[Route("api/readings")]
public class ReadingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReadingsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/readings?deviceSn=...&metric=Air%20Temperature&from=...&to=...&port=1
    [HttpGet]
// GET /api/readings/latest?deviceSn=...&metric=Air%20Temperature&port=1
[HttpGet("latest")]
public async Task<IActionResult> Latest(
    [FromQuery] string deviceSn,
    [FromQuery] string metric,
    [FromQuery] int? port,
    CancellationToken ct)
{
    var q = _db.Readings.AsNoTracking()
        .Where(r => r.DeviceSn == deviceSn && r.Metric == metric);

    if (port.HasValue)
        q = q.Where(r => r.PortNumber == port.Value);

    var row = await q
        .OrderByDescending(r => r.Mrid)   // ✅ latest
        .Select(r => new
        {
            r.DateTime,
            r.Value,
            r.Units,
            r.Mrid,
            r.PortNumber
        })
        .FirstOrDefaultAsync(ct);

    if (row == null) return NotFound("No readings found");

    return Ok(row);
}
}