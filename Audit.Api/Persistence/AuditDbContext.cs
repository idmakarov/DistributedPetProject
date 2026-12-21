using Audit.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Audit.Api.Persistence;

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(builder =>
        {
            builder.ToTable("audit_logs");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.HasIndex(x => x.UserId); // Index for quick history search on user
            builder.Property(x => x.Action).IsRequired().HasMaxLength(100);
        });
    }
}