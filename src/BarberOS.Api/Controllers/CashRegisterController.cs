using System.Data;
using System.Security.Claims;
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
[Route("api/cash-register")]
public sealed class CashRegisterController(BarberDbContext database) : TenantControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CashRegisterResponse>> Current()
    {
        var session = await database.CashRegisterSessions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.OrganizationId == OrganizationId && item.ClosedAtUtc == null);
        return await Summary(session);
    }

    [HttpPost("open")]
    public async Task<ActionResult<CashRegisterResponse>> Open(CashRegisterOpenRequest request)
    {
        if (request.OpeningCash < 0 || decimal.Round(request.OpeningCash, 2) != request.OpeningCash)
            return BadRequest(new { message = "Gjendja fillestare e arkës duhet të jetë zero ose pozitive me maksimum dy shifra dhjetore." });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session = new CashRegisterSession
        {
            OrganizationId = OrganizationId,
            OpenedByUserId = userId,
            OpeningCash = request.OpeningCash
        };
        database.CashRegisterSessions.Add(session);
        try
        {
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception) when
            (exception.InnerException is PostgresException { SqlState: "23505" or "40001" })
        {
            return Conflict(new { message = "Arka është hapur tashmë ose u hap njëkohësisht nga një përdorues tjetër." });
        }

        return Ok(await Summary(session));
    }

    [HttpPost("close")]
    public async Task<ActionResult<CashRegisterResponse>> Close(CashRegisterCloseRequest request)
    {
        if (request.ClosingCash < 0 || decimal.Round(request.ClosingCash, 2) != request.ClosingCash)
            return BadRequest(new { message = "Gjendja përfundimtare e arkës duhet të jetë zero ose pozitive me maksimum dy shifra dhjetore." });

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session = await database.CashRegisterSessions.SingleOrDefaultAsync(item =>
            item.OrganizationId == OrganizationId && item.ClosedAtUtc == null);
        if (session is null) return Conflict(new { message = "Nuk ka arkë të hapur për ta mbyllur." });

        var summary = await Summary(session);
        var closedAt = DateTime.UtcNow;
        session.ClosedAtUtc = closedAt;
        session.ClosingCash = request.ClosingCash;
        session.ExpectedCash = summary.ExpectedCash;
        session.Difference = request.ClosingCash - summary.ExpectedCash!.Value;
        try
        {
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (PostgresException exception) when (exception.SqlState == "40001")
        {
            return Conflict(new { message = "Arka u ndryshua njëkohësisht. Rifreskoni gjendjen dhe provoni përsëri." });
        }
        return Ok(new CashRegisterResponse(
            session.Id, false, session.OpenedAtUtc, session.OpeningCash, summary.CashSales,
            summary.CashExpenses, session.ExpectedCash, closedAt, session.ClosingCash, session.Difference));
    }

    private async Task<CashRegisterResponse> Summary(CashRegisterSession? session)
    {
        if (session is null)
            return new CashRegisterResponse(null, false, null, null, 0m, 0m, null, null, null, null);

        var cashSales = await database.Sales.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId && item.CashRegisterSessionId == session.Id)
            .SumAsync(item => (decimal?)item.CashAmount) ?? 0m;
        var cashExpenses = await database.Expenses.AsNoTracking()
            .Where(item => item.OrganizationId == OrganizationId &&
                           item.CashRegisterSessionId == session.Id && item.PaymentMethod == "Cash")
            .SumAsync(item => (decimal?)item.Amount) ?? 0m;
        var expectedCash = session.OpeningCash + cashSales - cashExpenses;
        return new CashRegisterResponse(
            session.Id, true, session.OpenedAtUtc, session.OpeningCash,
            cashSales, cashExpenses, expectedCash, null, null, null);
    }
}
