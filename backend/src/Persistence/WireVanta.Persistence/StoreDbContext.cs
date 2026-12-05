using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WireVanta.Persistence;

public sealed class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    internal DbSet<MachineSettingsRow> MachineSettings => Set<MachineSettingsRow>();
    internal DbSet<UserSettingsRow> UserSettings => Set<UserSettingsRow>();
    internal DbSet<MaintenanceRow> MaintenanceState => Set<MaintenanceRow>();
    internal DbSet<UsageBucketRow> UsageBuckets => Set<UsageBucketRow>();
    internal DbSet<DeviceSightingRow> DeviceSightings => Set<DeviceSightingRow>();
    internal DbSet<FirewallAuditRow> FirewallAudits => Set<FirewallAuditRow>();
    internal DbSet<QuotaPolicyRow> QuotaPolicies => Set<QuotaPolicyRow>();
    internal DbSet<QuotaPeriodRow> QuotaPeriods => Set<QuotaPeriodRow>();
    internal DbSet<QuotaThresholdRow> QuotaThresholds => Set<QuotaThresholdRow>();
    internal DbSet<DiagnosticRunRow> DiagnosticRuns => Set<DiagnosticRunRow>();
    internal DbSet<NotificationReadRow> NotificationReads => Set<NotificationReadRow>();
    internal DbSet<OutageRow> Outages => Set<OutageRow>();
    internal DbSet<AnomalyRow> Anomalies => Set<AnomalyRow>();
    internal DbSet<AnomalyFeedbackRow> AnomalyFeedback => Set<AnomalyFeedbackRow>();
    internal DbSet<ApplicationIdentityKeyRow> ApplicationIdentityKeys => Set<ApplicationIdentityKeyRow>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        var machine = builder.Entity<MachineSettingsRow>();
        machine.ToTable("MachineSettings", table => table.HasCheckConstraint("CK_MachineSettings_Singleton", "Id = 1 AND RetentionDays BETWEEN 1 AND 400 AND Revision >= 0"));
        machine.Property(row => row.Id).ValueGeneratedNever();
        machine.HasData(new MachineSettingsRow { Id = 1, CaptureEnabled = true, RetentionDays = 30, Revision = 0 });

        var user = builder.Entity<UserSettingsRow>();
        user.ToTable("UserSettings");
        user.HasKey(row => row.Sid);
        user.Property(row => row.Sid).HasMaxLength(184);
        user.Property(row => row.Locale).HasMaxLength(8);
        user.Property(row => row.Theme).HasMaxLength(8);

        var maintenance = builder.Entity<MaintenanceRow>();
        maintenance.ToTable("MaintenanceState", table => table.HasCheckConstraint("CK_MaintenanceState_Singleton", "Id = 1"));
        maintenance.Property(row => row.Id).ValueGeneratedNever();
        maintenance.HasData(new MaintenanceRow { Id = 1 });

        var usage = builder.Entity<UsageBucketRow>();
        usage.ToTable("UsageBuckets");
        usage.HasKey(row => new { row.Category, row.Key, row.BucketStartUtcMs });
        usage.HasIndex(row => row.BucketStartUtcMs);

        builder.Entity<DeviceSightingRow>().ToTable("DeviceSightings").HasKey(row => row.Id);
        builder.Entity<DeviceSightingRow>().HasIndex(row => row.LastSeenUtcMs);
        builder.Entity<QualitySampleRow>().ToTable("QualitySamples").HasKey(row => new { row.ObservedUtcMs, row.AdapterId });
        builder.Entity<OutageRow>().ToTable("Outages").HasKey(row => new { row.OpenedUtcMs, row.AdapterId });
        builder.Entity<FirewallAuditRow>().ToTable("FirewallAudits").HasKey(row => row.OperationId);
        builder.Entity<FirewallAuditRow>().HasIndex(row => row.Target);

        var rollups = builder.Entity<UsageRollupRow>();
        rollups.ToTable("UsageRollups").HasKey(row => new { row.Category, row.Key, row.BucketStartUtcMs });
        rollups.HasIndex(row => row.BucketStartUtcMs);
        builder.Entity<QuotaPolicyRow>().ToTable("QuotaPolicies").HasKey(row => row.RequesterSid);
        builder.Entity<QuotaPeriodRow>().ToTable("QuotaPeriods").HasKey(row => new { row.RequesterSid, row.Revision, row.StartUtcMs });
        builder.Entity<QuotaThresholdRow>().ToTable("QuotaThresholds").HasKey(row => new { row.RequesterSid, row.Revision, row.PeriodStartUtcMs, row.Percent });

        builder.Entity<DiagnosticRunRow>().ToTable("DiagnosticRuns").HasKey(row => row.Id);
        builder.Entity<DiagnosticRunRow>().HasIndex(row => new { row.RequesterSid, row.ObservedUtcMs });
        builder.Entity<NotificationReadRow>().ToTable("NotificationReads").HasKey(row => new { row.RequesterSid, row.Id });

        builder.Entity<AnomalyRow>().ToTable("UsageAnomalies").HasKey(row => row.Id);
        builder.Entity<AnomalyRow>().HasIndex(row => row.StartUtcMs);
        builder.Entity<AnomalyFeedbackRow>().ToTable("AnomalyFeedback").HasKey(row => new { row.RequesterSid, row.Id });
        builder.Entity<AnomalyFeedbackRow>().HasOne<AnomalyRow>().WithMany().HasForeignKey(row => row.Id).OnDelete(DeleteBehavior.Cascade);

        var applicationKey = builder.Entity<ApplicationIdentityKeyRow>();
        applicationKey.ToTable("ApplicationIdentityKeys",
            table => table.HasCheckConstraint("CK_ApplicationIdentityKeys_Singleton", "Id = 1 AND length(Key) = 32"));
        applicationKey.Property(row => row.Id).ValueGeneratedNever();
        applicationKey.Property(row => row.Key).IsRequired();
    }
}

internal sealed class MachineSettingsRow
{
    public int Id { get; set; }
    public bool CaptureEnabled { get; set; }
    public int RetentionDays { get; set; }
    public long Revision { get; set; }
}

internal sealed class ApplicationIdentityKeyRow
{
    public int Id { get; set; }
    public byte[] Key { get; set; } = [];
}

internal sealed class UserSettingsRow
{
    public string Sid { get; set; } = string.Empty;
    public string Locale { get; set; } = "en";
    public string Theme { get; set; } = "dark";
}

internal sealed class MaintenanceRow
{
    public int Id { get; set; }
    public long? LastBackupUtcMs { get; set; }
}

internal sealed class StoreDesignFactory : IDesignTimeDbContextFactory<StoreDbContext>
{
    public StoreDbContext CreateDbContext(string[] args)
    {
        return new StoreDbContext(new DbContextOptionsBuilder<StoreDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options);
    }
}
