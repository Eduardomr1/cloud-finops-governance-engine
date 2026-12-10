using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using FinOpsCore.Application.DTOs;

namespace FinOpsCore.Application.Services;

/// <summary>
/// Parses FinOps Open Cost and Usage Specification (FOCUS) CSV payloads into normalized records,
/// supporting both in-memory strings and streaming large files via <see cref="StreamReader"/>.
/// </summary>
public sealed class FocusCsvParser
{
    public IReadOnlyList<FocusBillingRecordInput> Parse(string csvContent)
    {
        if (string.IsNullOrWhiteSpace(csvContent))
            return [];

        var lines = csvContent
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (lines.Length < 2)
            throw new FormatException("FOCUS CSV must include a header row and at least one data row.");

        var headers = BuildHeaderMap(lines[0]);
        var results = new List<FocusBillingRecordInput>(lines.Length - 1);

        for (var i = 1; i < lines.Length; i++)
        {
            var record = ParseRow(lines[i], headers);
            if (record is not null)
                results.Add(record);
        }

        return results;
    }

    public async IAsyncEnumerable<FocusBillingRecordInput> ParseStreamAsync(
        Stream csvStream,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(csvStream);

        using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 16384, leaveOpen: true);

        string? headerLine;
        do
        {
            headerLine = await reader.ReadLineAsync(ct);
        } while (headerLine is not null && string.IsNullOrWhiteSpace(headerLine));

        if (headerLine is null)
            yield break;

        var headers = BuildHeaderMap(headerLine);
        var hasDataRow = false;

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var record = ParseRow(line, headers);
            if (record is not null)
            {
                hasDataRow = true;
                yield return record;
            }
        }

        if (!hasDataRow)
            throw new FormatException("FOCUS CSV must include a header row and at least one data row.");
    }

    private static Dictionary<string, int> BuildHeaderMap(string headerLine) =>
        SplitCsvLine(headerLine)
            .Select((h, idx) => (Header: h.Trim(), Index: idx))
            .ToDictionary(x => x.Header, x => x.Index, StringComparer.OrdinalIgnoreCase);

    private static FocusBillingRecordInput? ParseRow(string line, Dictionary<string, int> headers)
    {
        var cols = SplitCsvLine(line);
        if (cols.Count == 0)
            return null;

        string Get(string name, string fallback = "") =>
            headers.TryGetValue(name, out var idx) && idx < cols.Count ? cols[idx].Trim() : fallback;

        decimal GetDecimal(string name, decimal fallback = 0m) =>
            decimal.TryParse(Get(name), NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : fallback;

        decimal? GetNullableDecimal(string name) =>
            decimal.TryParse(Get(name), NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : null;

        bool GetBool(string name, bool fallback = true) =>
            bool.TryParse(Get(name), out var val) ? val : fallback;

        DateOnly GetDate(string name, DateOnly fallback) =>
            DateOnly.TryParse(Get(name), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : fallback;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = GetDate("BillingPeriodStart", new DateOnly(today.Year, today.Month, 1));
        var end = GetDate("BillingPeriodEnd", start.AddMonths(1).AddDays(-1));

        return new FocusBillingRecordInput(
            Provider: Get("ProviderName", Get("Provider")),
            ExternalAccountId: Get("SubAccountId", Get("ExternalAccountId", "default-account")),
            AccountName: Get("SubAccountName", Get("AccountName", "cloud-account")),
            CostCenterCode: Get("CostCenterCode", "CC-PLATFORM"),
            CostCenterName: Get("CostCenterName", "Core Platform & SRE"),
            BillingPeriodStart: start,
            BillingPeriodEnd: end,
            ServiceName: Get("ServiceName"),
            ServiceCategory: Get("ServiceCategory", "Compute"),
            ResourceId: Get("ResourceId"),
            ResourceName: Get("ResourceName", Get("ResourceId")),
            ResourceType: Get("ResourceType", "Standard"),
            Region: Get("RegionName", Get("Region", "global")),
            UsageQuantity: GetDecimal("ConsumedQuantity", GetDecimal("UsageQuantity", 1m)),
            UsageUnit: Get("ConsumedUnit", Get("UsageUnit", "Hours")),
            BilledCost: GetDecimal("BilledCost"),
            EffectiveCost: GetDecimal("EffectiveCost", GetDecimal("BilledCost")),
            Currency: Get("BillingCurrency", Get("Currency", "USD")),
            AvgCpuUtilizationPct: GetNullableDecimal("AvgCpuUtilizationPct"),
            IsAttached: GetBool("IsAttached", true));
    }

    private static List<string> SplitCsvLine(string line)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        foreach (var ch in line)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }
            if (ch == ',' && !inQuotes)
            {
                values.Add(current.ToString());
                current.Clear();
                continue;
            }
            current.Append(ch);
        }
        values.Add(current.ToString());
        return values;
    }
}
