using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class CurrencyConverterTests
{
    private readonly CurrencyConverter _sut = new();
    private readonly Dictionary<string, decimal> _rates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = 1.000000m,
        ["EUR"] = 1.085000m,
        ["GBP"] = 1.270000m,
        ["MXN"] = 0.050000m
    };

    [Theory]
    [InlineData(100.00, "USD", 100.0000)]
    [InlineData(100.00, "EUR", 108.5000)]
    [InlineData(200.00, "gbp", 254.0000)]
    [InlineData(1000.00, "MXN", 50.0000)]
    [InlineData(10.12345, "USD", 10.1235)]
    public void ConvertToUsd_SupportedCurrencies_NormalizesAndRoundsAwayFromZero(
        decimal amount, string currency, decimal expectedUsd)
    {
        var result = _sut.ConvertToUsd(amount, currency, _rates);
        Assert.Equal(expectedUsd, result);
    }

    [Fact]
    public void ConvertToUsd_UnsupportedCurrency_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => _sut.ConvertToUsd(50m, "JPY", _rates));
    }
}
