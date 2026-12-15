using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Infrastructure.Persistence;

public sealed class FinOpsDbContext(DbContextOptions<FinOpsDbContext> options) : DbContext(options)
{
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<CloudAccount> CloudAccounts => Set<CloudAccount>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<CostLineItem> CostLineItems => Set<CostLineItem>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<BudgetAlert> BudgetAlerts => Set<BudgetAlert>();
    public DbSet<OptimizationRecommendation> OptimizationRecommendations => Set<OptimizationRecommendation>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CostCenter>(e =>
        {
            e.ToTable("CostCenters");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.OwnerEmail).HasMaxLength(180).IsRequired();
            e.Property(x => x.Department).HasMaxLength(80).IsRequired();
        });

        modelBuilder.Entity<CloudAccount>(e =>
        {
            e.ToTable("CloudAccounts");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Provider, x.ExternalAccountId }).IsUnique();
            e.Property(x => x.Provider).HasMaxLength(16).IsRequired();
            e.Property(x => x.ExternalAccountId).HasMaxLength(128).IsRequired();
            e.Property(x => x.AccountName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Environment).HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<ImportBatch>(e =>
        {
            e.ToTable("ImportBatches");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
            e.Property(x => x.SourceFormat).HasMaxLength(32).IsRequired();
            e.Property(x => x.TotalBilledCost).HasPrecision(18, 4);
        });

        modelBuilder.Entity<CostLineItem>(e =>
        {
            e.ToTable("CostLineItems");
            e.HasKey(x => x.Id);
            e.Property(x => x.Provider).HasMaxLength(16).IsRequired();
            e.Property(x => x.ServiceName).HasMaxLength(100).IsRequired();
            e.Property(x => x.ServiceCategory).HasMaxLength(64).IsRequired();
            e.Property(x => x.ResourceId).HasMaxLength(256).IsRequired();
            e.Property(x => x.ResourceName).HasMaxLength(180).IsRequired();
            e.Property(x => x.ResourceType).HasMaxLength(80).IsRequired();
            e.Property(x => x.Region).HasMaxLength(64).IsRequired();
            e.Property(x => x.UsageUnit).HasMaxLength(32).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(8).IsRequired();
            e.Property(x => x.UsageQuantity).HasPrecision(18, 4);
            e.Property(x => x.BilledCost).HasPrecision(18, 4);
            e.Property(x => x.EffectiveCost).HasPrecision(18, 4);
            e.Property(x => x.AvgCpuUtilizationPct).HasPrecision(5, 2);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.ToTable("Budgets");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CostCenterId, x.PeriodYear, x.PeriodMonth }).IsUnique();
            e.Property(x => x.MonthlyLimitUsd).HasPrecision(18, 2);
            e.Property(x => x.WarningThresholdPct).HasPrecision(5, 2);
            e.Property(x => x.BreachThresholdPct).HasPrecision(5, 2);
        });

        modelBuilder.Entity<BudgetAlert>(e =>
        {
            e.ToTable("BudgetAlerts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Severity)
                .HasConversion(v => v.ToString(), v => Enum.Parse<AlertSeverity>(v))
                .HasMaxLength(16);
            e.Property(x => x.ConsumedAmountUsd).HasPrecision(18, 2);
            e.Property(x => x.BudgetLimitUsd).HasPrecision(18, 2);
            e.Property(x => x.UtilizationPct).HasPrecision(7, 2);
            e.Property(x => x.Message).HasMaxLength(400).IsRequired();
        });

        modelBuilder.Entity<OptimizationRecommendation>(e =>
        {
            e.ToTable("OptimizationRecommendations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Provider).HasMaxLength(16).IsRequired();
            e.Property(x => x.ResourceId).HasMaxLength(256).IsRequired();
            e.Property(x => x.ResourceName).HasMaxLength(180).IsRequired();
            e.Property(x => x.ResourceType).HasMaxLength(80).IsRequired();
            e.Property(x => x.Category)
                .HasConversion(v => v.ToString(), v => Enum.Parse<RecommendationCategory>(v))
                .HasMaxLength(48);
            e.Property(x => x.Status)
                .HasConversion(v => v.ToString(), v => Enum.Parse<RecommendationStatus>(v))
                .HasMaxLength(24);
            e.Property(x => x.Title).HasMaxLength(180).IsRequired();
            e.Property(x => x.Rationale).HasMaxLength(500).IsRequired();
            e.Property(x => x.EstimatedMonthlySavingsUsd).HasPrecision(18, 2);
            e.Property(x => x.EstimatedAnnualSavingsUsd).HasPrecision(18, 2);
            e.Property(x => x.AppliedBy).HasMaxLength(120);
        });

        modelBuilder.Entity<ExchangeRate>(e =>
        {
            e.ToTable("ExchangeRates");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CurrencyCode).IsUnique();
            e.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
            e.Property(x => x.RateToUsd).HasPrecision(18, 6);
        });
    }
}
