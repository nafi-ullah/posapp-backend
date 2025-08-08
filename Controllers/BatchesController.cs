using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using posapp.Data;
using posapp.Dtos;
using posapp.Services;



namespace posapp.Controllers;



[ApiController]
[Route("api/[controller]")]
public class BatchesController : ControllerBase
{
    private readonly IBatchService _svc;
    public BatchesController(IBatchService svc) { _svc = svc; }

    // POST /api/batches?status=created
    // body can be empty
    [HttpPost]
    public async Task<IActionResult> Create([FromQuery] string status = "created")
    {
        if (status.ToLowerInvariant() != "created")
            return BadRequest("Use status=created here or call /status endpoint.");

        var res = await _svc.CreateBatchAsync();
        return Ok(res);
    }

    // PUT /api/batches/{id}/status
    // { "status": "created|add|paid|cancelled", "givenAmount": 500, "paymentMethod": "Cash", "discountAmount": 10, "discountPercent": 5 }
    [HttpPut("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(long id, BatchUpsertDto dto)
    {
        try
        {
            var res = await _svc.UpdateStatusAsync(id, dto);
            return Ok(res);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    // POST /api/batches/{id}/items
    // { "barcode": "890...", "qty": 2, "unitPrice": 95 } (unitPrice optional)
    [HttpPost("{id:long}/items")]
    public async Task<IActionResult> AddItem(long id, BatchAddItemDto dto)
    {
        try
        {
            var res = await _svc.AddItemAsync(id, dto);
            return Ok(res);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    // POST /api/batches/{id}/checkout
    // { "status": "paid", "givenAmount": 500, "paymentMethod": "Cash", "returnedAmount": 50, "discountAmount": 0, "discountPercent": 0 }
    [HttpPost("{id:long}/checkout")]
    public async Task<IActionResult> Checkout(long id, BatchUpsertDto dto)
    {
        try
        {
            // Force status to "paid" regardless of input to ensure correct flow
            var forced = new BatchUpsertDto(
                Status: "paid",
                GivenAmount: dto.GivenAmount,
                PaymentMethod: dto.PaymentMethod,
                DiscountAmount: dto.DiscountAmount,
                DiscountPercent: dto.DiscountPercent,
                ReturnedAmount: dto.ReturnedAmount
            );

            var res = await _svc.UpdateStatusAsync(id, forced);
            return Ok(res);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // GET /api/batches
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DateTime? date) =>
        Ok(await _svc.GetAllAsync(date));

    // GET /api/batches/{id}
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id)
    {
        try { return Ok(await _svc.GetAsync(id)); }
        catch (InvalidOperationException ex) { return NotFound(new { error = ex.Message }); }
    }

    // GET /api/batches/latest-created
    [HttpGet("latest-created")]
    public async Task<IActionResult> GetLatestCreated()
    {
        var batch = await _svc.GetLatestCreatedAsync();
        if (batch == null)
            return NotFound(new { error = "No batch with status 'created' found" });
            
        return Ok(batch);
    }

    // in SalesController or BatchesController
    [HttpGet("daily-by-batch")]
    public async Task<IActionResult> DailyByBatch([FromServices] posapp.Data.AppDbContext db, [FromQuery] DateTime? date)
    {
        var day = (date ?? DateTime.UtcNow).Date;
        var next = day.AddDays(1);

        // paid batches that day -> sum their Sales created at the time of payment
        var total = await db.Sales.Where(s => s.SaleDate >= day && s.SaleDate < next)
                                .SumAsync(s => (decimal?)s.LineTotal) ?? 0m;

        var items = await db.Sales.Where(s => s.SaleDate >= day && s.SaleDate < next)
                                .SumAsync(s => (decimal?)s.Qty) ?? 0m;

        return Ok(new { date = day, total, items });
    }

    // GET /api/products/with-batches?from=...&to=...
    [HttpGet("with-batches")]
    public async Task<IActionResult> ProductsWithBatches([FromServices] AppDbContext db, DateTime? from, DateTime? to)
    {
        var q = db.BatchItems
            .Include(i => i.Product)
            .Include(i => i.Batch)
            .AsQueryable();

        if (from is not null && to is not null) q = q.Where(i => i.Batch!.CreatedAt >= from && i.Batch!.CreatedAt <= to);

        var rows = await q
            .GroupBy(i => new { i.ProductId, i.Product!.Name, i.Product!.Barcode })
            .Select(g => new {
                g.Key.ProductId,
                g.Key.Name,
                g.Key.Barcode,
                TotalQty = g.Sum(x => x.Qty),
                TotalAmount = g.Sum(x => x.LineTotal),
                Batches = g.Select(x => new {
                    x.BatchId,
                    x.Batch!.BatchCode,
                    x.Batch.Status,
                    x.Qty,
                    x.UnitPrice,
                    x.LineTotal
                }).ToList()
            }).ToListAsync();

        return Ok(rows);
    }


}
