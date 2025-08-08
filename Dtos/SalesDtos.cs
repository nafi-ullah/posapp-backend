namespace posapp.Dtos;

public record CheckoutItemDto(string Barcode, decimal Qty, decimal? UnitPrice);
public record CheckoutRequest(long CashierId, IEnumerable<CheckoutItemDto> Items);
public record CheckoutResponse(long ReceiptId, DateTime SaleDate, decimal Subtotal, int Lines, IEnumerable<object> LinesDetail);

public record DailySummaryItem(DateTime Date, decimal Total, decimal Items);
