using InventoryManagementApi.DTOs.Stocks;

namespace InventoryManagementApi.Services;

public interface IStockService
{
    Task StockInAsync(StockInRequest request, string? createdBy, CancellationToken cancellationToken = default);
    Task StockOutAsync(StockOutRequest request, string? createdBy, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TransactionResponse>> GetTransactionHistoryAsync(int limit = 100, int offset = 0, int? productId = null, CancellationToken cancellationToken = default);
}
