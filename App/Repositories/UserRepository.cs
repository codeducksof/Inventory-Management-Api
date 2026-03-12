using Dapper;
using InventoryManagementApi.Data;
using InventoryManagementApi.Models;
using Microsoft.Data.SqlClient;

namespace InventoryManagementApi.Repositories;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<int> GetUserCountAsync(CancellationToken cancellationToken = default);
    Task<int> CreateAsync(User user, CancellationToken cancellationToken = default);
}

public class UserRepository : IUserRepository
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public UserRepository(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = "SELECT Id, Username, PasswordHash, DisplayName, IsActive, CreatedAt FROM Users WHERE Username = @Username AND IsActive = 1";
        return await conn.QueryFirstOrDefaultAsync<User>(new CommandDefinition(sql, new { Username = username }, cancellationToken: cancellationToken));
    }

    public async Task<int> GetUserCountAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(1) FROM Users", cancellationToken: cancellationToken));
    }

    public async Task<int> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        await using var conn = _connectionFactory.Create();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
            INSERT INTO Users (Username, PasswordHash, DisplayName, IsActive)
            VALUES (@Username, @PasswordHash, @DisplayName, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, user, cancellationToken: cancellationToken));
    }
}
