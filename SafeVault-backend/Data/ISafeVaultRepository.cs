using SafeVault.Models;

namespace SafeVault.Data;

public interface ISafeVaultRepository {
    Task EnsureSchemaAsync();
    Task<UserRecord> AddUserAsync(string username, string email);
    Task<UserRecord> RegisterUserAsync(string username, string email, string passwordHash, string role);
    Task<bool> IsUsernameOrEmailInUseAsync(string username, string email);
    Task<bool> HasAnyAdminAsync();
    Task<(bool Success, UserRecord? User)> VerifyLoginAsync(string username, string password);
    Task<bool> UpdateUserRoleAsync(string username, string role);
    Task<List<UserRecord>> GetUsersAsync();
    Task<List<UserRecord>> SearchUsersAsync(string searchTerm, int maxResults);
}