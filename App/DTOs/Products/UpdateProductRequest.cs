namespace InventoryManagementApi.DTOs.Products;

public class UpdateProductRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public decimal? UnitPrice { get; set; }
    public bool? IsActive { get; set; }
}
