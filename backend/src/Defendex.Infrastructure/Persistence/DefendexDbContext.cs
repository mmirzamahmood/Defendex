using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Environment = Defendex.Domain.Environment;

namespace Defendex.Infrastructure.Persistence;

public class DefendexDbContext(DbContextOptions<DefendexDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Environment> Environments => Set<Environment>();
    public DbSet<AgentAsset> Assets => Set<AgentAsset>();
    public DbSet<SecurityAlert> Alerts => Set<SecurityAlert>();
    public DbSet<AlertNote> AlertNotes => Set<AlertNote>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentAlert> IncidentAlerts => Set<IncidentAlert>();
    public DbSet<IncidentAsset> IncidentAssets => Set<IncidentAsset>();
    public DbSet<IncidentActivity> IncidentActivity => Set<IncidentActivity>();
    public DbSet<VulnerabilityFinding> Vulnerabilities => Set<VulnerabilityFinding>();
    public DbSet<Integration> Integrations => Set<Integration>();
    public DbSet<SyncRun> SyncRuns => Set<SyncRun>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName).HasMaxLength(200);
            entity.HasIndex(u => u.EnvironmentId);
        });

        builder.Entity<Environment>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(200);
        });

        builder.Entity<AgentAsset>(entity =>
        {
            entity.Property(a => a.ConnectionState).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.SourceAgentId).HasMaxLength(128);
            entity.HasIndex(a => new { a.EnvironmentId, a.SourceAgentId });
            entity.HasOne(a => a.Environment).WithMany()
                .HasForeignKey(a => a.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SecurityAlert>(entity =>
        {
            entity.Property(a => a.Priority).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.Disposition).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.DedupFingerprint).HasMaxLength(64);
            entity.HasIndex(a => a.DedupFingerprint).IsUnique();
            entity.HasIndex(a => a.OccurredAtUtc);
            entity.HasIndex(a => new { a.EnvironmentId, a.Priority, a.Status });
            entity.HasIndex(a => a.AssetId);
            entity.HasOne(a => a.Environment).WithMany()
                .HasForeignKey(a => a.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Asset).WithMany(asset => asset.Alerts)
                .HasForeignKey(a => a.AssetId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(a => a.Integration).WithMany()
                .HasForeignKey(a => a.IntegrationId).OnDelete(DeleteBehavior.SetNull);
            entity.Ignore(a => a.RuleGroups);
        });

        builder.Entity<AlertNote>(entity =>
        {
            entity.HasOne(n => n.Alert).WithMany(a => a.Notes)
                .HasForeignKey(n => n.AlertId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Incident>(entity =>
        {
            entity.Property(i => i.Severity).HasConversion<string>().HasMaxLength(32);
            entity.Property(i => i.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(i => new { i.EnvironmentId, i.Status });
            entity.HasOne(i => i.Environment).WithMany()
                .HasForeignKey(i => i.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<IncidentAlert>(entity =>
        {
            entity.HasKey(x => new { x.IncidentId, x.AlertId });
            entity.HasOne(x => x.Incident).WithMany(i => i.IncidentAlerts)
                .HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Alert).WithMany(a => a.IncidentAlerts)
                .HasForeignKey(x => x.AlertId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<IncidentAsset>(entity =>
        {
            entity.HasKey(x => new { x.IncidentId, x.AssetId });
            entity.HasOne(x => x.Incident).WithMany(i => i.IncidentAssets)
                .HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Asset).WithMany()
                .HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<IncidentActivity>(entity =>
        {
            entity.HasOne(x => x.Incident).WithMany(i => i.Activity)
                .HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.IncidentId, x.CreatedAtUtc });
        });

        builder.Entity<VulnerabilityFinding>(entity =>
        {
            entity.Property(v => v.Severity).HasConversion<string>().HasMaxLength(32);
            entity.Property(v => v.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(v => new { v.EnvironmentId, v.Severity, v.Status });
            entity.HasOne(v => v.Asset).WithMany(a => a.Vulnerabilities)
                .HasForeignKey(v => v.AssetId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(v => v.Environment).WithMany()
                .HasForeignKey(v => v.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Integration>(entity =>
        {
            entity.Property(i => i.Health).HasConversion<string>().HasMaxLength(32);
            entity.HasOne(i => i.Environment).WithMany()
                .HasForeignKey(i => i.EnvironmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SyncRun>(entity =>
        {
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasOne(s => s.Integration).WithMany(i => i.SyncRuns)
                .HasForeignKey(s => s.IntegrationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditEvent>(entity =>
        {
            entity.HasIndex(a => a.CreatedAtUtc);
            entity.HasIndex(a => a.Action);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.HasIndex(n => new { n.RecipientId, n.ReadAtUtc });
        });
    }
}
