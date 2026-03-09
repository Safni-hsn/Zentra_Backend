using Microsoft.EntityFrameworkCore;
using ZentraBackend.Data;
using ZentraBackend.Models;
using ZentraBackend.Zentra;

namespace ZentraBackend.Services;

public class ZentraSyncService
{
    private readonly AppDbContext _db;
    private readonly ZentraClient _zentra;

    public ZentraSyncService(AppDbContext db, ZentraClient zentra)
    {
        _db = db;
        _zentra = zentra;
    }

    public async Task<(int inserted, long newLastMrid)> SyncIncrementalAsync(
        string deviceSn,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken ct = default)
    {
        var device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceSn == deviceSn, ct);
        if (device == null)
        {
            device = new Device { DeviceSn = deviceSn };
            _db.Devices.Add(device);
            await _db.SaveChangesAsync(ct);
        }

        long startMrid = device.LastMridSynced + 1;
        long maxMridSeen = device.LastMridSynced;
        int totalInserted = 0;

        int pageNum = 1;
        const int perPage = 1000;

        while (true)
        {
            var resp = await _zentra.GetReadingsAsync(deviceSn, start, end, startMrid, perPage, pageNum, ct);

            // Flatten
            var toInsert = new List<Reading>();

            foreach (var kv in resp.Data) // kv.Key = metric name
            {
                var metricName = kv.Key;

                foreach (var block in kv.Value)
                {
                    var port = block.Metadata.PortNumber;
                    var units = block.Metadata.Units?.Trim() ?? "";

                    foreach (var r in block.Readings)
                    {
                        // parse datetime like "2026-02-02 14:45:00+05:00"
                        if (!DateTimeOffset.TryParse(r.DateTime, out var dto))
                            continue;

                        maxMridSeen = Math.Max(maxMridSeen, r.Mrid);

                        toInsert.Add(new Reading
                        {
                            DeviceSn = deviceSn,
                            Metric = metricName,
                            PortNumber = port,
                            Units = units,
                            DateTime = dto,
                            Value = r.Value,
                            Precision = r.Precision,
                            Mrid = r.Mrid,
                            ErrorFlag = r.ErrorFlag,
                            ErrorDescription = r.ErrorDescription
                        });
                    }
                }
            }

            // Insert with duplicate-skip (unique index will protect)
            // We try-catch per batch; if duplicates exist, we insert one-by-one fallback.
            if (toInsert.Count > 0)
            {
                foreach (var item in toInsert)
                {
                    _db.Readings.Add(item);
                    try
                    {
                        await _db.SaveChangesAsync(ct);
                        totalInserted++;
                    }
                    catch (DbUpdateException)
                    {
                        _db.ChangeTracker.Clear(); // duplicate, ignore safely
                    }
                }
            }

            // Stop if no next page OR nothing returned
            if (string.IsNullOrWhiteSpace(resp.Pagination.NextUrl) || resp.Data.Count == 0)
                break;

            pageNum++;
        }

        // Update device sync state
        device.LastMridSynced = maxMridSeen;
        device.LastSyncAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        return (totalInserted, maxMridSeen);
    }
}