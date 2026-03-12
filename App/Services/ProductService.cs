using InventoryManagementApi.DTOs.Products;
using InventoryManagementApi.Models;
using InventoryManagementApi.Repositories;

namespace InventoryManagementApi.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        return product == null ? null : MapToResponse(product);
    }

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var list = await _productRepository.GetAllAsync(activeOnly, cancellationToken);
        return list.Select(MapToResponse).ToList();
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCreateRequest(request);
        var existing = await _productRepository.GetByCodeAsync(request.Code.Trim(), cancellationToken);
        if (existing != null)
            throw new InvalidOperationException($"Product with code '{request.Code}' already exists.");

        var product = new Product
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            UnitPrice = request.UnitPrice,
            StockQuantity = 0,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var id = await _productRepository.CreateAsync(product, cancellationToken);
        product.Id = id;
        return MapToResponse(product);
    }

    public async Task<ProductResponse?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product == null) return null;

        if (request.Name != null) product.Name = request.Name.Trim();
        if (request.Description != null) product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        if (request.UnitPrice.HasValue) product.UnitPrice = request.UnitPrice.Value;
        if (request.IsActive.HasValue) product.IsActive = request.IsActive.Value;

        await _productRepository.UpdateAsync(product, cancellationToken);
        return MapToResponse(product);
    }

    private static void ValidateCreateRequest(CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            throw new ArgumentException("Product code is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Product name is required.", nameof(request));
        if (request.UnitPrice < 0)
            throw new ArgumentException("Unit price cannot be negative.", nameof(request));
    }

    private static ProductResponse MapToResponse(Product p) => new()
    {
        Id = p.Id,
        Code = p.Code,
        Name = p.Name,
        Description = p.Description,
        UnitPrice = p.UnitPrice,
        StockQuantity = p.StockQuantity,
        IsActive = p.IsActive,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
