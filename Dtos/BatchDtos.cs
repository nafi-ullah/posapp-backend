namespace posapp.Dtos;

public record BatchUpsertDto(
    string? Status,                // "created" | "add" | "paid" | "cancelled"
    decimal? GivenAmount,          // only on "paid"
    string? PaymentMethod,         // CASH|CARD|BKASH|NAGAD
    decimal? DiscountAmount,
    decimal? DiscountPercent,
    decimal? ReturnedAmount        // optional; if null, server computes
);

public record BatchAddItemDto(string Barcode, decimal Qty, decimal? UnitPrice);

public record BatchResponse(
    long Id,
    string BatchCode,
    string CustomerId,
    string Status,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal DiscountPercent,
    decimal Payable,               // Subtotal - discounts
    decimal GivenAmount,
    string PaymentMethod,
    decimal ReturnedAmount,
    long? ProductId,               // Latest product added to the batch
    string? ProductName,           // Name of the latest product added
    IEnumerable<object> Items
);
