namespace BarberOS.Api.Models;

public static class SaleRefundRules
{
    public static bool CanRefundCashSale(Sale sale) =>
        !sale.IsRefunded &&
        sale.Amount > 0 &&
        sale.PaymentMethod == "Cash" &&
        sale.CashAmount == sale.Amount &&
        sale.CardAmount == 0;
}
