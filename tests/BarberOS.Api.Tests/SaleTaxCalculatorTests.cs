using BarberOS.Api.Models;

namespace BarberOS.Api.Tests;

public sealed class SaleTaxCalculatorTests
{
    [Theory]
    [InlineData(118, 18, 100, 18)]
    [InlineData(120, 20, 100, 20)]
    [InlineData(10, 0, 10, 0)]
    [InlineData(1, 18, 0.85, 0.15)]
    public void Splits_tax_inclusive_sale_totals(
        decimal grossAmount, decimal rate, decimal expectedNet, decimal expectedVat)
    {
        var result = SaleTaxCalculator.SplitInclusive(grossAmount, rate);

        Assert.Equal(expectedNet, result.NetAmount);
        Assert.Equal(expectedVat, result.VatAmount);
    }

    [Theory]
    [InlineData("Kosovo", 18)]
    [InlineData("North Macedonia", 18)]
    [InlineData("Albania", 20)]
    public void Provides_standard_default_rate_by_country(string country, decimal expectedRate)
    {
        Assert.Equal(expectedRate, SaleTaxCalculator.StandardRateForCountry(country));
    }
}
