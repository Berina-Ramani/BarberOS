namespace BarberOS.Api.Models;

public static class PromotionRules
{
    public static decimal CalculateDiscount(decimal amount, string discountType, decimal discountValue)
    {
        if (amount <= 0 || discountValue <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        var discount = discountType switch
        {
            "Percent" when discountValue <= 100 => amount * discountValue / 100m,
            "Amount" => discountValue,
            _ => throw new ArgumentException("Discount type or value is invalid.", nameof(discountType))
        };
        return decimal.Round(Math.Min(discount, amount - 0.01m), 2, MidpointRounding.AwayFromZero);
    }
}
