using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberOS.Api.Tests;

public sealed class SaleRefundTests
{
    [Fact]
    public void Full_cash_sale_can_be_refunded()
    {
        var sale = NewSale();

        Assert.True(SaleRefundRules.CanRefundCashSale(sale));
    }

    [Theory]
    [InlineData("Card", 0, 25)]
    [InlineData("Split", 10, 15)]
    public void Non_cash_or_split_sale_cannot_be_refunded_as_cash(
        string paymentMethod, decimal cashAmount, decimal cardAmount)
    {
        var sale = NewSale();
        sale.PaymentMethod = paymentMethod;
        sale.CashAmount = cashAmount;
        sale.CardAmount = cardAmount;

        Assert.False(SaleRefundRules.CanRefundCashSale(sale));
    }

    [Fact]
    public void Previously_refunded_sale_cannot_be_refunded_again()
    {
        var sale = NewSale();
        sale.IsRefunded = true;

        Assert.False(SaleRefundRules.CanRefundCashSale(sale));
    }

    [Fact]
    public void Refund_table_prevents_multiple_refunds_for_one_sale()
    {
        var options = new DbContextOptionsBuilder<BarberDbContext>()
            .UseNpgsql("Host=localhost;Database=barberos_test")
            .Options;
        using var database = new BarberDbContext(options);
        var index = database.Model.FindEntityType(typeof(SaleRefund))!.GetIndexes()
            .Single(item => item.IsUnique);

        Assert.Equal(["OrganizationId", "SaleId"], index.Properties.Select(item => item.Name));
    }

    private static Sale NewSale() => new()
    {
        Amount = 25,
        CashAmount = 25,
        CardAmount = 0,
        PaymentMethod = "Cash"
    };
}
