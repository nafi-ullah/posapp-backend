namespace posapp.Dtos;

public record ProductCreateDto(string Barcode, string Name, string? Unit, decimal SellPrice, decimal StockQty);
public record ProductUpdateDto(string Name, string? Unit, decimal SellPrice, decimal StockQty);
