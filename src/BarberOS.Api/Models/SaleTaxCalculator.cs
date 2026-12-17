namespace BarberOS.Api.Models;

public sealed record SaleTaxBreakdown(decimal NetAmount, decimal VatAmount);

public static class SaleTaxCalculator
{
    public static SaleTaxBreakdown SplitInclusive(decimal grossAmount, decimal vatRatePercent)
    {
        if (grossAmount < 0 || vatRatePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(grossAmount));

        var vatAmount = vatRatePercent == 0
            ? 0
            : decimal.Round(grossAmount * vatRatePercent / (100m + vatRatePercent), 2,
                MidpointRounding.AwayFromZero);
        return new SaleTaxBreakdown(grossAmount - vatAmount, vatAmount);
    }

    public static decimal StandardRateForCountry(string country) =>
        country switch
        {
            "Albania" => 20m,
            "Kosovo" or "North Macedonia" => 18m,
            _ => 0m
        };
}
