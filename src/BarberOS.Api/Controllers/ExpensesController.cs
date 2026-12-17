using System.Data;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarberOS.Api.Controllers;

[ApiController]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = Roles.Owner + "," + Roles.Manager)]
[Route("api/expenses")]
public sealed class ExpensesController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExpenseResponse>>> List() =>
        await database.Expenses.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(100)
            .Select(item => new ExpenseResponse(
                item.Id, item.Amount, item.PaymentMethod, item.Category, item.Notes, item.CreatedAtUtc))
            .ToArrayAsync();

    [HttpPost]
    public async Task<ActionResult<ExpenseResponse>> Create(ExpenseRequest request)
    {
        var category = request.Category?.Trim();
        var notes = request.Notes?.Trim();
        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount ||
            request.PaymentMethod is not ("Cash" or "Card") ||
            string.IsNullOrWhiteSpace(category) || category.Length > 80 || notes?.Length > 500)
            return BadRequest(new { message = "Kontrolloni shumën, mënyrën e pagesës, kategorinë dhe shënimet e shpenzimit." });

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var register = await database.CashRegisterSessions.SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.ClosedAtUtc == null);
        if (request.PaymentMethod == "Cash" && register is null)
            return Conflict(new { message = "Hapni arkën para se të regjistroni një shpenzim me para në dorë." });

        var expense = new Expense
        {
            OrganizationId = OrganizationId,
            CashRegisterSessionId = register?.Id,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Category = category,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes
        };
        database.Expenses.Add(expense);
        try
        {
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Arka u mbyll njëkohësisht. Rifreskoni dhe provoni përsëri." });
        }
        return Created($"/api/expenses/{expense.Id}", new ExpenseResponse(
            expense.Id, expense.Amount, expense.PaymentMethod, expense.Category, expense.Notes, expense.CreatedAtUtc));
    }
}
