using System.ComponentModel.DataAnnotations;

namespace posapp.Models;

public class Sale
{
    public long Id { get; set; }

    public DateTime SaleDate { get; set; } = DateTime.UtcNow;

    // denormalized for quick lookup/receipt
    [Required, MaxLength(64)]
    public string Barcode { get; set; } = default!;

    public long ProductId { get; set; }
    public Product? Product { get; set; }

    // qty per line (sold quantity)
    [Range(0.001, 999999999)]
    public decimal Qty { get; set; }

    // price at the time of sale
    [Range(0, 999999999)]
    public decimal UnitPrice { get; set; }

    [Range(0, 999999999)]
    public decimal LineTotal { get; set; }

    public long? CashierId { get; set; } // optional link to user
}
