using Microsoft.EntityFrameworkCore;
using posapp.Data;
using posapp.Dtos;
using posapp.Models;

namespace posapp.Services;

public class CheckoutService : ICheckoutService
{
    private readonly AppDbContext _db;
    public CheckoutService(AppDbContext db) => _db = db;

    public async Task<CheckoutResponse> CheckoutAsync(CheckoutRequest request)
    {
        using var tx = await _db.Database.BeginTransactionAsync();

        var now = DateTime.UtcNow;
        decimal subtotal = 0;
        var linesOut = new List<object>();
        int lines = 0;

        foreach (var item in request.Items)
        {
            // find product by barcode
            var product = await _db.Products.SingleOrDefaultAsync(p => p.Barcode == item.Barcode);
            if (product == null) throw new InvalidOperationException($"Product not found: {item.Barcode}");

            if (item.Qty <= 0) throw new InvalidOperationException("Qty must be > 0");

            if (product.StockQty < item.Qty)
                throw new InvalidOperationException($"Insufficient stock for {product.Name} ({product.Barcode}). In stock: {product.StockQty}");

            // price = specified or current sell price
            var price = item.UnitPrice ?? product.SellPrice;
            var lineTotal = Math.Round(price * item.Qty, 2);

            // create sale row (one per line item)
            var sale = new Sale
            {
                SaleDate = now,
                Barcode = product.Barcode,
                ProductId = product.Id,
                Qty = item.Qty,
                UnitPrice = price,
                LineTotal = lineTotal,
                CashierId = request.CashierId
            };
            _db.Sales.Add(sale);

            // deduct stock
            product.StockQty -= item.Qty;

            subtotal += lineTotal;
            lines++;

            linesOut.Add(new {
                product.Barcode, product.Name, item.Qty, UnitPrice = price, LineTotal = lineTotal
            });
        }

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        // Use the last sale Id as "receipt" id (simple)
        var receiptId = await _db.Sales.OrderByDescending(s => s.Id).Select(s => s.Id).FirstAsync();

        return new CheckoutResponse(receiptId, now, subtotal, lines, linesOut);
    }
}
