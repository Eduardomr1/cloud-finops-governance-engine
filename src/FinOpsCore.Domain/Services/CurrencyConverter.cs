namespace FinOpsCore.Domain.Services;

/// <summary>
/// Normalizes multi-currency cloud billing amounts (EUR, GBP, MXN, USD) into USD
/// using configured exchange rates and deterministic AwayFromZero rounding.
/// </summary>
public sealed class CurrencyConverter
{
    public decimal ConvertToUsd(decimal amount, string currencyCode, IReadOnlyDictionary<string, decimal> ratesToUsd)
    {
        ArgumentNullException.ThrowIfNull(ratesToUsd);

        if (string.IsNullOrWhiteSpace(currencyCode))
            return decimal.Round(amount, 4, MidpointRounding.AwayFromZero);

        var normalized = currencyCode.Trim().ToUpperInvariant();
        if (normalized == "USD")
            return decimal.Round(amount, 4, MidpointRounding.AwayFromZero);

        if (!ratesToUsd.TryGetValue(normalized, out var rate) || rate <= 0m)
            throw new InvalidOperationException($"Unsupported or unconfigured billing currency '{currencyCode}'.");

        return decimal.Round(amount * rate, 4, MidpointRounding.AwayFromZero);
    }
}
