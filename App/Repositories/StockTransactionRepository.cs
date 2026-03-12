using Dapper;
using InventoryManagementApi.Data;
using InventoryManagementApi.Models;
using Microsoft.Data.SqlClient;

namespace InventoryManagementApi.Repositories;

public interface IStockTransactionRepository
{
    Task<int> AddAsync(StockTransaction transaction, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockTransaction>> GetByProductIdAsync(int productId, int limit = 100, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockTransaction>> GetAllAsync(int limit = 100, int offset = 0, CancellationToken cancellationToken = default);
}

public class StockTransactionRepository : IStockTransactionRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public StockTransactionRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> AddAsync(StockTransaction transaction, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
            INSERT INTO StockTransactions (ProductId, TransactionType, Quantity, Reference, CreatedBy)
            VALUES (@ProductId, @TransactionType, @Quantity, @Reference, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, transaction, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<StockTransaction>> GetByProductIdAsync(int productId, int limit = 100, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
            SELECT Id, ProductId, TransactionType, Quantity, Reference, CreatedBy, CreatedAt
            FROM StockTransactions WHERE ProductId = @ProductId
            ORDER BY CreatedAt DESC OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY";
        var list = await conn.QueryAsync<StockTransaction>(new CommandDefinition(sql, new { ProductId = productId, Limit = limit }, cancellationToken: cancellationToken));
        return list.ToList();
    }

    public async Task<IReadOnlyList<StockTransaction>> GetAllAsync(int limit = 100, int offset = 0, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
            SELECT Id, ProductId, TransactionType, Quantity, Reference, CreatedBy, CreatedAt
            FROM StockTransactions
            ORDER BY CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
        var list = await conn.QueryAsync<StockTransaction>(new CommandDefinition(sql, new { Offset = offset, Limit = limit }, cancellationToken: cancellationToken));
        return list.ToList();
    }
}
