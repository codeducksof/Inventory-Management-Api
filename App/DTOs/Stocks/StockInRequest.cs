namespace InventoryManagementApi.DTOs.Stocks;

public class StockInRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
}
