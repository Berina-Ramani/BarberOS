using BarberOS.Api.Models;

namespace BarberOS.Api.Tests;

public sealed class CommissionCalculatorTests
{
    [Theory]
    [InlineData(100, 10, 10)]
    [InlineData(10.05, 50, 5.03)]
    [InlineData(100, 0, 0)]
    public void Calculates_commission_from_net_amount_and_rounds_to_cents(
        decimal netAmount, decimal ratePercent, decimal expected)
    {
        Assert.Equal(expected, CommissionCalculator.Calculate(netAmount, ratePercent));
    }
}
