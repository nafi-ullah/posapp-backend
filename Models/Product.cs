using System.ComponentModel.DataAnnotations;

namespace posapp.Models;

public class Product
{
    public long Id { get; set; }

    [Required, MaxLength(64)]
    public string Barcode { get; set; } = default!; // unique

    [Required, MaxLength(255)]
    public string Name { get; set; } = default!;

    [MaxLength(16)]
    public string? Unit { get; set; } // pcs, kg, ltr, etc.

    [Range(0, 999999999)]
    public decimal SellPrice { get; set; }

    // Using decimal(12,3) equivalent
    [Range(0, 999999999)]
    public decimal StockQty { get; set; }

    // Optimistic concurrency guard
    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
