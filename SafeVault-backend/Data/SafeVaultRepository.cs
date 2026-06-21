using MySqlConnector;
using SafeVault.Models;
using SafeVault.Security;
using System.Data;

namespace SafeVault.Data;

public sealed class SafeVaultRepository(string connectionString) : ISafeVaultRepository {
    private readonly string _connectionString = connectionString;

    public async Task EnsureSchemaAsync() {
        const string createUsersSql = """
            CREATE TABLE IF NOT EXISTS Users (
                UserID INT PRIMARY KEY AUTO_INCREMENT,
                Username VARCHAR(100),
                Email VARCHAR(100),
                Role VARCHAR(20) NOT NULL DEFAULT 'user'
            );
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using (var createCommand = new MySqlCommand(createUsersSql, connection)) {
            await createCommand.ExecuteNonQueryAsync();
        }

        if (!await ColumnExistsAsync(connection, "Users", "PasswordHash")) {
            const string addPasswordHashSql = """
                ALTER TABLE Users ADD COLUMN PasswordHash VARCHAR(256) NULL;
                """;

            await using var alterCommand = new MySqlCommand(addPasswordHashSql, connection);
            await alterCommand.ExecuteNonQueryAsync();
        }

        if (!await ColumnExistsAsync(connection, "Users", "Role")) {
            const string addRoleSql = """
                ALTER TABLE Users
                ADD COLUMN Role VARCHAR(20) NOT NULL DEFAULT 'user';
                """;

            await using var alterCommand = new MySqlCommand(addRoleSql, connection);
            await alterCommand.ExecuteNonQueryAsync();
        }

        const string backfillRoleSql = """
            UPDATE Users
            SET Role = 'user'
            WHERE Role IS NULL OR TRIM(Role) = '';
            """;

        await using (var backfillRoleCommand = new MySqlCommand(backfillRoleSql, connection)) {
            await backfillRoleCommand.ExecuteNonQueryAsync();
        }

        var submissionsExists = await TableExistsAsync(connection, "submissions");
        if (!submissionsExists) {
            return;
        }

        const string migrateSql = """
            INSERT INTO Users (Username, Email)
            SELECT s.Username, LEFT(s.Email, 100)
            FROM submissions s
            LEFT JOIN Users u ON u.Username = s.Username AND u.Email = LEFT(s.Email, 100)
            WHERE u.UserID IS NULL;
            """;

        await using var migrateCommand = new MySqlCommand(migrateSql, connection);
        await migrateCommand.ExecuteNonQueryAsync();
    }

    public async Task<UserRecord> AddUserAsync(string username, string email) {
        const string sql = """
            INSERT INTO Users (Username, Email, Role)
            VALUES (@username, @email, @role);
            SELECT LAST_INSERT_ID();
            """;

        var trimmedEmail = email.Length > 100 ? email[..100] : email;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@email", MySqlDbType.VarChar, 100).Value = trimmedEmail;
        command.Parameters.Add("@role", MySqlDbType.VarChar, 20).Value = "user";

        var idObj = await command.ExecuteScalarAsync();
        var id = Convert.ToInt32(idObj);

        return new UserRecord(id, username, trimmedEmail, "user");
    }

    public async Task<UserRecord> RegisterUserAsync(string username, string email, string passwordHash, string role) {
        const string sql = """
            INSERT INTO Users (Username, Email, PasswordHash, Role)
            VALUES (@username, @email, @passwordHash, @role);
            SELECT LAST_INSERT_ID();
            """;

        var trimmedEmail = email.Length > 100 ? email[..100] : email;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@email", MySqlDbType.VarChar, 100).Value = trimmedEmail;
        command.Parameters.Add("@passwordHash", MySqlDbType.VarChar, 256).Value = passwordHash;
        command.Parameters.Add("@role", MySqlDbType.VarChar, 20).Value = role;

        var idObj = await command.ExecuteScalarAsync();
        var id = Convert.ToInt32(idObj);

        return new UserRecord(id, username, trimmedEmail, role);
    }

    public async Task<bool> IsUsernameOrEmailInUseAsync(string username, string email) {
        const string sql = """
            SELECT COUNT(*)
            FROM Users
            WHERE Username = @username OR Email = @email;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@email", MySqlDbType.VarChar, 100).Value = email;

        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count > 0;
    }

    public async Task<bool> HasAnyAdminAsync() {
        const string sql = """
            SELECT COUNT(*)
            FROM Users
            WHERE Role = 'admin';
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);

        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count > 0;
    }

    public async Task<(bool Success, UserRecord? User)> VerifyLoginAsync(string username, string password) {
        const string sql = """
            SELECT UserID, Username, Email, PasswordHash, Role
            FROM Users
            WHERE Username = @username
            LIMIT 1;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow);

        if (!await reader.ReadAsync())
            return (false, null);

        var ordinal = reader.GetOrdinal("PasswordHash");
        if (reader.IsDBNull(ordinal))
            return (false, null);

        var storedHash = reader.GetString(ordinal);
        var user = new UserRecord(
            reader.GetInt32("UserID"),
            reader.GetString("Username"),
            reader.GetString("Email"),
            reader.GetString("Role"));

        var verified = PasswordHasher.VerifyPassword(password, storedHash);
        return (verified, verified ? user : null);
    }

    public async Task<bool> UpdateUserRoleAsync(string username, string role) {
        const string sql = """
            UPDATE Users
            SET Role = @role
            WHERE Username = @username
            LIMIT 1;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@role", MySqlDbType.VarChar, 20).Value = role;
        var rows = await command.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<List<UserRecord>> GetUsersAsync() {
        const string sql = """
            SELECT UserID, Username, Email, Role
            FROM Users
            ORDER BY UserID DESC;
            """;

        var result = new List<UserRecord>();

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync()) {
            result.Add(new UserRecord(
                reader.GetInt32("UserID"),
                reader.GetString("Username"),
                reader.GetString("Email"),
                reader.GetString("Role")
            ));
        }

        return result;
    }

    public async Task<List<UserRecord>> SearchUsersAsync(string searchTerm, int maxResults) {
        const string sql = """
            SELECT UserID, Username, Email, Role
            FROM Users
            WHERE Username LIKE @pattern ESCAPE '\\' OR Email LIKE @pattern ESCAPE '\\'
            ORDER BY UserID DESC
            LIMIT @maxResults;
            """;

        var result = new List<UserRecord>();
        var escaped = EscapeLikePattern(searchTerm);
        var pattern = $"%{escaped}%";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@pattern", MySqlDbType.VarChar, 120).Value = pattern;
        command.Parameters.Add("@maxResults", MySqlDbType.Int32).Value = maxResults;
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);

        while (await reader.ReadAsync()) {
            result.Add(new UserRecord(
                reader.GetInt32("UserID"),
                reader.GetString("Username"),
                reader.GetString("Email"),
                reader.GetString("Role")
            ));
        }

        return result;
    }

    private static async Task<bool> TableExistsAsync(MySqlConnection connection, string tableName) {
        const string sql = """
            SELECT COUNT(*)
            FROM information_schema.tables
            WHERE table_schema = DATABASE() AND table_name = @tableName;
            """;

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@tableName", MySqlDbType.VarChar, 64).Value = tableName;
        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count > 0;
    }

    private static async Task<bool> ColumnExistsAsync(MySqlConnection connection, string tableName, string columnName) {
        const string sql = """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName AND COLUMN_NAME = @columnName;
            """;

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@tableName", MySqlDbType.VarChar, 64).Value = tableName;
        command.Parameters.Add("@columnName", MySqlDbType.VarChar, 64).Value = columnName;
        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count > 0;
    }

    private static string EscapeLikePattern(string input) {
        return input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }
}