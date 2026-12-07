using System.Globalization;
using System.Text;
using FinOpsCore.Domain.Entities;

namespace FinOpsCore.Application.Services;

public sealed class CsvExportService
{
    public string ExportCostLineItems(IEnumerable<CostLineItem> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Provider,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,Region,BillingPeriodStart,BillingPeriodEnd,UsageQuantity,UsageUnit,BilledCost,EffectiveCost,Currency");

        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                Escape(item.Provider),
                Escape(item.ServiceName),
                Escape(item.ServiceCategory),
                Escape(item.ResourceId),
                Escape(item.ResourceName),
                Escape(item.ResourceType),
                Escape(item.Region),
                item.BillingPeriodStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                item.BillingPeriodEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                item.UsageQuantity.ToString("F4", CultureInfo.InvariantCulture),
                Escape(item.UsageUnit),
                item.BilledCost.ToString("F4", CultureInfo.InvariantCulture),
                item.EffectiveCost.ToString("F4", CultureInfo.InvariantCulture),
                Escape(item.Currency)));
        }

        return sb.ToString();
    }

    private static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

        return value;
    }
}
