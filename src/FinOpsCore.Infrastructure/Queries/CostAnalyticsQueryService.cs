using System.Data;
using Dapper;
using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Infrastructure.Queries;

/// <summary>
/// High-performance read query service using Dapper over the underlying database connection.
/// </summary>
public sealed class CostAnalyticsQueryService(FinOpsDbContext db) : ICostAnalyticsQueryService
{
    private sealed class LineItemSummaryRow
    {
        public string Provider { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public object CostCenterId { get; set; } = string.Empty;
        public string CostCenterCode { get; set; } = string.Empty;
        public string CostCenterName { get; set; } = string.Empty;
        public decimal BilledCost { get; set; }
        public decimal EffectiveCost { get; set; }
    }

    public async Task<CostSummaryDto> GetCostSummaryAsync(string? provider, string? costCenterCode, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        const string sql = """
            SELECT
                cli.Provider,
                cli.ServiceName,
                cc.Id AS CostCenterId,
                cc.Code AS CostCenterCode,
                cc.Name AS CostCenterName,
                cli.BilledCost,
                cli.EffectiveCost
            FROM CostLineItems cli
            INNER JOIN CostCenters cc ON cc.Id = cli.CostCenterId
            WHERE (@Provider IS NULL OR cli.Provider = @Provider)
              AND (@CostCenterCode IS NULL OR cc.Code = @CostCenterCode)
            """;

        var rows = (await conn.QueryAsync<LineItemSummaryRow>(
            new CommandDefinition(sql, new
            {
                Provider = string.IsNullOrWhiteSpace(provider) ? null : provider.Trim(),
                CostCenterCode = string.IsNullOrWhiteSpace(costCenterCode) ? null : costCenterCode.Trim().ToUpperInvariant()
            }, cancellationToken: ct))).ToList();

        const string savingsSql = "SELECT COALESCE(SUM(EstimatedMonthlySavingsUsd), 0) FROM OptimizationRecommendations WHERE Status = 'Pending'";
        var potentialSavingsObj = await conn.ExecuteScalarAsync<object>(new CommandDefinition(savingsSql, cancellationToken: ct));
        var potentialSavings = Convert.ToDecimal(potentialSavingsObj ?? 0m, System.Globalization.CultureInfo.InvariantCulture);

        const string alertsSql = "SELECT COUNT(*) FROM BudgetAlerts WHERE IsAcknowledged = 0";
        var activeAlerts = await conn.ExecuteScalarAsync<int>(new CommandDefinition(alertsSql, cancellationToken: ct));

        var totalBilled = rows.Sum(r => r.BilledCost);
        var totalEffective = rows.Sum(r => r.EffectiveCost);

        var byProvider = rows
            .GroupBy(r => r.Provider)
            .Select(g =>
            {
                var eff = g.Sum(x => x.EffectiveCost);
                var share = totalEffective > 0m ? decimal.Round((eff / totalEffective) * 100m, 2, MidpointRounding.AwayFromZero) : 0m;
                return new ProviderSpendDto(g.Key, g.Sum(x => x.BilledCost), eff, share);
            })
            .OrderByDescending(x => x.EffectiveCost)
            .ToList();

        var topServices = rows
            .GroupBy(r => new { r.Provider, r.ServiceName })
            .Select(g => new ServiceSpendDto(g.Key.Provider, g.Key.ServiceName, g.Sum(x => x.EffectiveCost), g.Count()))
            .OrderByDescending(x => x.EffectiveCost)
            .Take(8)
            .ToList();

        var byCostCenter = rows
            .GroupBy(r => new { CostCenterId = Guid.Parse(r.CostCenterId.ToString()!), r.CostCenterCode, r.CostCenterName })
            .Select(g => new CostCenterSpendDto(g.Key.CostCenterId, g.Key.CostCenterCode, g.Key.CostCenterName, g.Sum(x => x.EffectiveCost)))
            .OrderByDescending(x => x.EffectiveCost)
            .ToList();

        return new CostSummaryDto(
            totalBilled,
            totalEffective,
            potentialSavings,
            activeAlerts,
            byProvider,
            topServices,
            byCostCenter);
    }

    public async Task<IReadOnlyList<CostLineItem>> GetCostLineItemsForExportAsync(string? provider, string? costCenterCode, CancellationToken ct)
    {
        var query = from cli in db.CostLineItems.AsNoTracking()
                    join cc in db.CostCenters.AsNoTracking() on cli.CostCenterId equals cc.Id
                    select new { Item = cli, CostCenterCode = cc.Code };

        if (!string.IsNullOrWhiteSpace(provider))
            query = query.Where(x => x.Item.Provider == provider.Trim());

        if (!string.IsNullOrWhiteSpace(costCenterCode))
        {
            var normalized = costCenterCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.CostCenterCode == normalized);
        }

        return (await query
            .Select(x => x.Item)
            .ToListAsync(ct))
            .OrderByDescending(x => x.EffectiveCost)
            .ToList();
    }
}
