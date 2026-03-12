using Dapper;
using InventoryManagementApi.Data;
using Microsoft.Data.SqlClient;

namespace InventoryManagementApi.Repositories;

public interface IStockRepository
{
    Task RecordStockInAsync(int productId, int quantity, string? reference, string? createdBy, CancellationToken cancellationToken = default);
    Task RecordStockOutAsync(int productId, int quantity, string? reference, string? createdBy, CancellationToken cancellationToken = default);
}

public class StockRepository : IStockRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public StockRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task RecordStockInAsync(int productId, int quantity, string? reference, string? createdBy, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        await using var tran = conn.BeginTransaction();
        try
        {
            const string updateSql = "UPDATE Products SET StockQuantity = StockQuantity + @Quantity, UpdatedAt = GETUTCDATE() WHERE Id = @ProductId";
            await conn.ExecuteAsync(new CommandDefinition(updateSql, new { ProductId = productId, Quantity = quantity }, cancellationToken: cancellationToken, transaction: tran));
            const string insertSql = "INSERT INTO StockTransactions (ProductId, TransactionType, Quantity, Reference, CreatedBy) VALUES (@ProductId, 'IN', @Quantity, @Reference, @CreatedBy)";
            await conn.ExecuteAsync(new CommandDefinition(insertSql, new { ProductId = productId, Quantity = quantity, Reference = reference ?? (object)DBNull.Value, CreatedBy = createdBy ?? (object)DBNull.Value }, cancellationToken: cancellationToken, transaction: tran));
            await tran.CommitAsync(cancellationToken);
        }
        catch
        {
            await tran.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task RecordStockOutAsync(int productId, int quantity, string? reference, string? createdBy, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        await using var tran = conn.BeginTransaction();
        try
        {
            const string updateSql = "UPDATE Products SET StockQuantity = StockQuantity - @Quantity, UpdatedAt = GETUTCDATE() WHERE Id = @ProductId AND StockQuantity >= @Quantity";
            var rows = await conn.ExecuteAsync(new CommandDefinition(updateSql, new { ProductId = productId, Quantity = quantity }, cancellationToken: cancellationToken, transaction: tran));
            if (rows == 0)
            {
                await tran.RollbackAsync(cancellationToken);
                throw new InvalidOperationException("Insufficient stock or product not found.");
            }
            const string insertSql = "INSERT INTO StockTransactions (ProductId, TransactionType, Quantity, Reference, CreatedBy) VALUES (@ProductId, 'OUT', @Quantity, @Reference, @CreatedBy)";
            await conn.ExecuteAsync(new CommandDefinition(insertSql, new { ProductId = productId, Quantity = quantity, Reference = reference ?? (object)DBNull.Value, CreatedBy = createdBy ?? (object)DBNull.Value }, cancellationToken: cancellationToken, transaction: tran));
            await tran.CommitAsync(cancellationToken);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch
        {
            await tran.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
