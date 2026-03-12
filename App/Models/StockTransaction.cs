namespace InventoryManagementApi.Models;

public class StockTransaction
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string TransactionType { get; set; } = string.Empty; // "IN" | "OUT"
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}
