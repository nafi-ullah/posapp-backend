using System.ComponentModel.DataAnnotations;

namespace posapp.Models;

public class BatchItem
{
    public long Id { get; set; }

    public long BatchId { get; set; }
    public Batch? Batch { get; set; }

    public long ProductId { get; set; }
    public Product? Product { get; set; }

    [Required, MaxLength(64)]
    public string Barcode { get; set; } = default!;

    public decimal Qty { get; set; }

    // snapshot price; defaults to Product.SellPrice when added
    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; } // Qty * UnitPrice (no discount; discount applied at batch level)
}
