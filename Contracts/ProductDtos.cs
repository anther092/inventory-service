namespace WarehouseLeftoversWeb.Contracts;

public record CreateProductRequest(string Sku, string Name, int TotalQuantity);

public record UpdateProductRequest(string Name, int TotalQuantity);

public record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    int TotalQuantity,
    int ReservedQuantity,
    int AvailableQuantity);
    
public record ReserveRequest(int Quantity);