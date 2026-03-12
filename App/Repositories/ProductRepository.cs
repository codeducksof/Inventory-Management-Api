using Dapper;
using InventoryManagementApi.Data;
using InventoryManagementApi.Models;
using Microsoft.Data.SqlClient;

namespace InventoryManagementApi.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<int> CreateAsync(Product product, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken = default);
    Task<bool> UpdateStockAsync(int productId, int newQuantity, CancellationToken cancellationToken = default);
}

public class ProductRepository : IProductRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public ProductRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = "SELECT Id, Code, Name, Description, UnitPrice, StockQuantity, IsActive, CreatedAt, UpdatedAt FROM Products WHERE Id = @Id";
        return await conn.QueryFirstOrDefaultAsync<Product>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<Product?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = "SELECT Id, Code, Name, Description, UnitPrice, StockQuantity, IsActive, CreatedAt, UpdatedAt FROM Products WHERE Code = @Code";
        return await conn.QueryFirstOrDefaultAsync<Product>(new CommandDefinition(sql, new { Code = code }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        var sql = "SELECT Id, Code, Name, Description, UnitPrice, StockQuantity, IsActive, CreatedAt, UpdatedAt FROM Products";
        if (activeOnly) sql += " WHERE IsActive = 1";
        sql += " ORDER BY Code";
        var list = await conn.QueryAsync<Product>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return list.ToList();
    }

    public async Task<int> CreateAsync(Product product, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
            INSERT INTO Products (Code, Name, Description, UnitPrice, StockQuantity, IsActive)
            VALUES (@Code, @Name, @Description, @UnitPrice, @StockQuantity, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, product, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
            UPDATE Products SET Name = @Name, Description = @Description, UnitPrice = @UnitPrice, IsActive = @IsActive, UpdatedAt = GETUTCDATE()
            WHERE Id = @Id";
        var rows = await conn.ExecuteAsync(new CommandDefinition(sql, product, cancellationToken: cancellationToken));
        return rows > 0;
    }

    public async Task<bool> UpdateStockAsync(int productId, int newQuantity, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = "UPDATE Products SET StockQuantity = @Quantity, UpdatedAt = GETUTCDATE() WHERE Id = @ProductId";
        var rows = await conn.ExecuteAsync(new CommandDefinition(sql, new { ProductId = productId, Quantity = newQuantity }, cancellationToken: cancellationToken));
        return rows > 0;
    }
}
