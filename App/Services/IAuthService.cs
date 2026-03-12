using InventoryManagementApi.DTOs.Auth;

namespace InventoryManagementApi.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task EnsureAdminUserAsync(CancellationToken cancellationToken = default);
}
