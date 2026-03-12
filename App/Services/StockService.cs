using InventoryManagementApi.Data;
using InventoryManagementApi.DTOs.Stocks;
using InventoryManagementApi.Models;
using InventoryManagementApi.Repositories;

namespace InventoryManagementApi.Services;

public class StockService : IStockService
{
    private readonly IStockRepository _stockRepository;
    private readonly IProductRepository _productRepository;
    private readonly IStockTransactionRepository _transactionRepository;

    public StockService(
        IStockRepository stockRepository,
        IProductRepository productRepository,
        IStockTransactionRepository transactionRepository)
    {
        _stockRepository = stockRepository;
        _productRepository = productRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task StockInAsync(StockInRequest request, string? createdBy, CancellationToken cancellationToken = default)
    {
        ValidateStockRequest(request.ProductId, request.Quantity);
        var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product == null)
            throw new InvalidOperationException("Product not found.");
        if (!product.IsActive)
            throw new InvalidOperationException("Product is not active.");

        await _stockRepository.RecordStockInAsync(request.ProductId, request.Quantity, request.Reference, createdBy, cancellationToken);
    }

    public async Task StockOutAsync(StockOutRequest request, string? createdBy, CancellationToken cancellationToken = default)
    {
        ValidateStockRequest(request.ProductId, request.Quantity);
        var product = await _productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product == null)
            throw new InvalidOperationException("Product not found.");
        if (!product.IsActive)
            throw new InvalidOperationException("Product is not active.");
        if (product.StockQuantity < request.Quantity)
            throw new InvalidOperationException($"Insufficient stock. Available: {product.StockQuantity}.");

        await _stockRepository.RecordStockOutAsync(request.ProductId, request.Quantity, request.Reference, createdBy, cancellationToken);
    }

    public async Task<IReadOnlyList<TransactionResponse>> GetTransactionHistoryAsync(int limit = 100, int offset = 0, int? productId = null, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 500);
        offset = Math.Max(0, offset);

        IReadOnlyList<StockTransaction> transactions;
        if (productId.HasValue)
            transactions = await _transactionRepository.GetByProductIdAsync(productId.Value, limit, cancellationToken);
        else
            transactions = await _transactionRepository.GetAllAsync(limit, offset, cancellationToken);

        if (transactions.Count == 0)
            return Array.Empty<TransactionResponse>();

        var productIds = transactions.Select(t => t.ProductId).Distinct().ToList();
        var products = await GetProductsByIdsAsync(productIds, cancellationToken);
        var productMap = products.ToDictionary(p => p.Id);

        return transactions.Select(t =>
        {
            var product = productMap.GetValueOrDefault(t.ProductId);
            return new TransactionResponse
            {
                Id = t.Id,
                ProductId = t.ProductId,
                ProductCode = product?.Code,
                ProductName = product?.Name,
                TransactionType = t.TransactionType,
                Quantity = t.Quantity,
                Reference = t.Reference,
                CreatedBy = t.CreatedBy,
                CreatedAt = t.CreatedAt
            };
        }).ToList();
    }

    private async Task<IReadOnlyList<Product>> GetProductsByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0) return Array.Empty<Product>();
        var results = new List<Product>();
        foreach (var id in idList)
        {
            var product = await _productRepository.GetByIdAsync(id, cancellationToken);
            if (product != null) results.Add(product);
        }
        return results;
    }

    private static void ValidateStockRequest(int productId, int quantity)
    {
        if (productId <= 0)
            throw new ArgumentException("Invalid product ID.", nameof(productId));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
    }
}
