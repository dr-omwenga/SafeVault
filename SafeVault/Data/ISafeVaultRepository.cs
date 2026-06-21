using SafeVault.Models;

namespace SafeVault.Data;

public interface ISafeVaultRepository
{
    Task EnsureSchemaAsync();
    Task<UserRecord> AddUserAsync(string username, string email);
    Task<UserRecord> RegisterUserAsync(string username, string email, string passwordHash);
    Task<(bool Success, UserRecord? User)> VerifyLoginAsync(string username, string password);
    Task<List<UserRecord>> GetUsersAsync();
    Task<List<UserRecord>> SearchUsersAsync(string searchTerm, int maxResults);
}
