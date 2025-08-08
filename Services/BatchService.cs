using Microsoft.EntityFrameworkCore;
using posapp.Data;
using posapp.Dtos;
using posapp.Models;

namespace posapp.Services;

public class BatchService : IBatchService
{
    private readonly AppDbContext _db;
    private readonly ICheckoutService _checkout;

    public BatchService(AppDbContext db, ICheckoutService checkout)
    {
        _db = db; _checkout = checkout;
    }

    private static string NewShortCode() =>
        Convert.ToBase64String(Guid.NewGuid().ToByteArray())
            .Replace("=", "").Replace("+", "").Replace("/", "")
            .Substring(0, 12);

    private static decimal CalcSubtotal(IEnumerable<BatchItem> items) =>
        items.Sum(x => Math.Round(x.UnitPrice * x.Qty, 2));

    private static BatchResponse Map(Batch b)
    {
        var subtotal = CalcSubtotal(b.Items);
        var discountFlat = b.DiscountAmount;
        var discountPctVal = Math.Round(subtotal * (b.DiscountPercent / 100m), 2);
        var payable = Math.Max(0, subtotal - discountFlat - discountPctVal);

        return new BatchResponse(
            b.Id,
            b.BatchCode,
            b.CustomerId,
            b.Status.ToString(),
            subtotal,
            b.DiscountAmount,
            b.DiscountPercent,
            payable,
            b.GivenAmount,
            b.PaymentMethod.ToString(),
            b.ReturnedAmount,
            b.ProductId,
            b.Product?.Name,
            b.Items.Select(i => new
            {
                i.Id,
                i.Barcode,
                ProductName = i.Product!.Name,
                i.Qty,
                i.UnitPrice,
                i.LineTotal
            })
        );
    }

    public async Task<BatchResponse> CreateBatchAsync()
    {
        var batch = new Batch
        {
            BatchCode = NewShortCode(),
            CustomerId = NewShortCode(),
            Status = BatchStatus.Created
        };
        _db.Batches.Add(batch);
        await _db.SaveChangesAsync();
        return Map(await _db.Batches.Include(x => x.Items).ThenInclude(i => i.Product)
                                    .Include(x => x.Product)
                                    .SingleAsync(x => x.Id == batch.Id));
    }

    public async Task<BatchResponse> AddItemAsync(long batchId, BatchAddItemDto item)
    {
        var batch = await _db.Batches.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == batchId)
                    ?? throw new InvalidOperationException("Batch not found");

        // Only allow adding items to batches with status "Created"
        if (batch.Status != BatchStatus.Created)
            throw new InvalidOperationException("Can only add items to batches with status 'Created'");

        var product = await _db.Products.SingleOrDefaultAsync(p => p.Barcode == item.Barcode)
                      ?? throw new InvalidOperationException($"Product not found: {item.Barcode}");

        // snapshot price at the time of add
        var unitPrice = item.UnitPrice ?? product.SellPrice;

        // merge with existing line if same product
        var existing = batch.Items.FirstOrDefault(x => x.ProductId == product.Id);
        if (existing is null)
        {
            batch.Items.Add(new BatchItem
            {
                ProductId = product.Id,
                Barcode = product.Barcode,
                Qty = item.Qty,
                UnitPrice = unitPrice,
                LineTotal = Math.Round(unitPrice * item.Qty, 2)
            });
        }
        else
        {
            existing.Qty += item.Qty;
            existing.UnitPrice = unitPrice; // last price wins
            existing.LineTotal = Math.Round(existing.UnitPrice * existing.Qty, 2);
        }

        // Update the batch with the latest product ID
        batch.ProductId = product.Id;
        batch.UpdatedAt = DateTime.UtcNow;
        // Keep status as "Created" - don't change to "Add"

        await _db.SaveChangesAsync();

        // reload with products for response
        batch = await _db.Batches.Include(x => x.Items).ThenInclude(i => i.Product)
                                 .Include(x => x.Product) // Include the Product relationship
                                 .SingleAsync(x => x.Id == batchId);
        return Map(batch);
    }

    public async Task<BatchResponse> UpdateStatusAsync(long batchId, BatchUpsertDto dto)
    {
        var batch = await _db.Batches.Include(x => x.Items).ThenInclude(i => i.Product)
                                     .Include(x => x.Product)
                                     .SingleOrDefaultAsync(x => x.Id == batchId)
                    ?? throw new InvalidOperationException("Batch not found");

        // normalize status
        var statusStr = dto.Status?.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        if (statusStr is "created")
        {
            // no-op other than ensuring it exists
            if (batch.Status == BatchStatus.Paid) throw new InvalidOperationException("Batch already paid");
            batch.Status = BatchStatus.Created;
            batch.UpdatedAt = now;
            await _db.SaveChangesAsync();
            return Map(batch);
        }

        if (statusStr is "add")
        {
            // "add" from this endpoint means update batch meta (e.g., discounts) but not items
            if (batch.Status == BatchStatus.Paid) throw new InvalidOperationException("Batch already paid");
            batch.Status = BatchStatus.Add;
            batch.DiscountAmount = dto.DiscountAmount ?? batch.DiscountAmount;
            batch.DiscountPercent = dto.DiscountPercent ?? batch.DiscountPercent;
            batch.UpdatedAt = now;
            await _db.SaveChangesAsync();
            return Map(batch);
        }

        if (statusStr is "paid")
        {
            if (!batch.Items.Any())
                throw new InvalidOperationException("Batch has no items to pay");

            // compute totals
            var subtotal = CalcSubtotal(batch.Items);
            var discountFlat = dto.DiscountAmount ?? batch.DiscountAmount;
            var discountPct = dto.DiscountPercent ?? batch.DiscountPercent;
            var discountPctVal = Math.Round(subtotal * (discountPct / 100m), 2);
            var payable = Math.Max(0, subtotal - discountFlat - discountPctVal);

            var given = dto.GivenAmount ?? 0m;
            var method = Enum.TryParse<PaymentMethod>(dto.PaymentMethod ?? "", true, out var pm) ? pm : PaymentMethod.Cash;
            var returned = dto.ReturnedAmount ?? Math.Max(0, given - payable);

            // Compose checkout request from items
            var items = batch.Items.Select(i => new Dtos.CheckoutItemDto(i.Barcode, i.Qty, i.UnitPrice)).ToList();

            // Call existing checkout to insert Sales + deduct stock atomically
            // CheckoutAsync manages its own transaction, so we don't need to wrap it
            var receipt = await _checkout.CheckoutAsync(new Dtos.CheckoutRequest(0, items)); // CashierId 0 or pass real

            // Save payment meta into batch
            batch.Status = BatchStatus.Paid;
            batch.GivenAmount = given;
            batch.PaymentMethod = method;
            batch.ReturnedAmount = returned;
            batch.DiscountAmount = discountFlat;
            batch.DiscountPercent = discountPct;
            batch.UpdatedAt = now;

            await _db.SaveChangesAsync();

            // reload with products
            batch = await _db.Batches.Include(x => x.Items).ThenInclude(i => i.Product)
                                     .Include(x => x.Product)
                                     .SingleAsync(x => x.Id == batchId);
            return Map(batch);
        }

        if (statusStr is "cancelled")
        {
            if (batch.Status == BatchStatus.Paid)
                throw new InvalidOperationException("Cannot cancel a paid batch");
            batch.Status = BatchStatus.Cancelled;
            batch.UpdatedAt = now;
            await _db.SaveChangesAsync();
            return Map(batch);
        }

        throw new InvalidOperationException("Unknown status. Use: created | add | paid | cancelled");
    }

    public async Task<BatchResponse> GetAsync(long batchId)
    {
        var batch = await _db.Batches
            .Include(b => b.Items).ThenInclude(i => i.Product)
            .Include(b => b.Product)
            .SingleOrDefaultAsync(b => b.Id == batchId)
            ?? throw new InvalidOperationException("Batch not found");
        return Map(batch);
    }

    public async Task<IEnumerable<BatchResponse>> GetAllAsync(DateTime? date = null)
    {
        var q = _db.Batches.Include(b => b.Items).ThenInclude(i => i.Product)
                           .Include(b => b.Product)
                           .AsQueryable();
        if (date is not null)
        {
            var d = date.Value.Date; var n = d.AddDays(1);
            q = q.Where(b => b.CreatedAt >= d && b.CreatedAt < n);
        }
        var list = await q.OrderByDescending(b => b.Id).ToListAsync();
        return list.Select(Map);
    }
    
    public async Task<BatchResponse?> GetLatestCreatedAsync()
    {
        var batch = await _db.Batches
            .Include(b => b.Items)
            .ThenInclude(i => i.Product)
            .Include(b => b.Product)
            .Where(b => b.Status == BatchStatus.Created)
            .OrderByDescending(b => b.Id)
            .FirstOrDefaultAsync();
            
        return batch != null ? Map(batch) : null;
    }
    

}
