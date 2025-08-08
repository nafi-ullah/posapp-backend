using System.ComponentModel.DataAnnotations;

namespace posapp.Models;

public enum BatchStatus { Created, Add, Paid, Cancelled }
public enum PaymentMethod { None, Cash, Card, BKash, Nagad }

public class Batch
{
    public long Id { get; set; }

    [MaxLength(24)]
    public string BatchCode { get; set; } = default!; // human-friendly id (e.g., short GUID)

    [MaxLength(24)]
    public string CustomerId { get; set; } = default!; // random per-batch customer id

    public BatchStatus Status { get; set; } = BatchStatus.Created;

    // Track the latest product added to this batch
    public long? ProductId { get; set; }
    public Product? Product { get; set; }

    // money fields (captured at payment time)
    public decimal GivenAmount { get; set; }      // money received
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.None;
    public decimal ReturnedAmount { get; set; }   // change
    public decimal DiscountAmount { get; set; }   // flat discount
    public decimal DiscountPercent { get; set; }  // extra: percent discount

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<BatchItem> Items { get; set; } = new List<BatchItem>();
}
