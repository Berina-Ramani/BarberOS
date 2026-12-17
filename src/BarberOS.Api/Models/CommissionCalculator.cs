namespace BarberOS.Api.Models;

public static class CommissionCalculator
{
    public static decimal Calculate(decimal netAmount, decimal ratePercent) =>
        decimal.Round(netAmount * ratePercent / 100m, 2, MidpointRounding.AwayFromZero);
}
