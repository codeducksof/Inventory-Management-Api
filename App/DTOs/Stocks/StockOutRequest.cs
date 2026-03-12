namespace InventoryManagementApi.DTOs.Stocks;

public class StockOutRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
}
