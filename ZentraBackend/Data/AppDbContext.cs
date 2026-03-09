using Microsoft.EntityFrameworkCore;
using ZentraBackend.Models;

namespace ZentraBackend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Reading> Readings => Set<Reading>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // avoid duplicates for same device/metric/port/mrid
        modelBuilder.Entity<Reading>()
            .HasIndex(r => new { r.DeviceSn, r.Metric, r.PortNumber, r.Mrid })
            .IsUnique();
    }
}