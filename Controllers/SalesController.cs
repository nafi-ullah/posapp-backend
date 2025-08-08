using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using posapp.Data;
using posapp.Dtos;
using posapp.Services;

namespace posapp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICheckoutService _checkout;
    public SalesController(AppDbContext db, ICheckoutService checkout)
    {
        _db = db; _checkout = checkout;
    }

    // Multi-item checkout (atomic)
    [Authorize(Roles = "Admin,Cashier")]
    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(CheckoutRequest req)
    {
        try
        {
            var receipt = await _checkout.CheckoutAsync(req);
            return Ok(receipt);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Per-day totals
    [Authorize(Roles = "Admin")]
    [HttpGet("daily")]
    public async Task<IActionResult> Daily([FromQuery] DateTime? date)
    {
        var day = (date ?? DateTime.UtcNow).Date;
        var next = day.AddDays(1);

        var q = _db.Sales.Where(s => s.SaleDate >= day && s.SaleDate < next);

        var total = await q.SumAsync(s => (decimal?)s.LineTotal) ?? 0m;
        var items = await q.SumAsync(s => (decimal?)s.Qty) ?? 0m;

        var lines = await q
            .GroupBy(s => s.Barcode)
            .Select(g => new {
                Barcode = g.Key,
                Qty = g.Sum(x => x.Qty),
                Amount = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.Amount)
            .ToListAsync();

        return Ok(new { date = day, total, items, lines });
    }

    // Range summary (optional)
    [Authorize(Roles = "Admin")]
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var rows = await _db.Sales
            .Where(s => s.SaleDate >= from && s.SaleDate <= to)
            .GroupBy(s => s.SaleDate.Date)
            .Select(g => new { date = g.Key, total = g.Sum(x => x.LineTotal), items = g.Sum(x => x.Qty) })
            .OrderBy(x => x.date)
            .ToListAsync();
        return Ok(rows);
    }
}
