using MySqlConnector;
using SafeVault.Models;
using SafeVault.Security;
using System.Data;

namespace SafeVault.Data;

public sealed class SafeVaultRepository(string connectionString) : ISafeVaultRepository
{
    private readonly string _connectionString = connectionString;

    public async Task EnsureSchemaAsync()
    {
        const string createUsersSql = """
            CREATE TABLE IF NOT EXISTS Users (
                UserID INT PRIMARY KEY AUTO_INCREMENT,
                Username VARCHAR(100),
                Email VARCHAR(100)
            );
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using (var createCommand = new MySqlCommand(createUsersSql, connection))
        {
            await createCommand.ExecuteNonQueryAsync();
        }

        if (!await ColumnExistsAsync(connection, "Users", "PasswordHash"))
        {
            const string addPasswordHashSql = """
                ALTER TABLE Users ADD COLUMN PasswordHash VARCHAR(256) NULL;
                """;

            await using var alterCommand = new MySqlCommand(addPasswordHashSql, connection);
            await alterCommand.ExecuteNonQueryAsync();
        }

        var submissionsExists = await TableExistsAsync(connection, "submissions");
        if (!submissionsExists)
        {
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

    public async Task<UserRecord> AddUserAsync(string username, string email)
    {
        const string sql = """
            INSERT INTO Users (Username, Email)
            VALUES (@username, @email);
            SELECT LAST_INSERT_ID();
            """;

        var trimmedEmail = email.Length > 100 ? email[..100] : email;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@email", MySqlDbType.VarChar, 100).Value = trimmedEmail;

        var idObj = await command.ExecuteScalarAsync();
        var id = Convert.ToInt32(idObj);

        return new UserRecord(id, username, trimmedEmail);
    }

    public async Task<UserRecord> RegisterUserAsync(string username, string email, string passwordHash)
    {
        const string sql = """
            INSERT INTO Users (Username, Email, PasswordHash)
            VALUES (@username, @email, @passwordHash);
            SELECT LAST_INSERT_ID();
            """;

        var trimmedEmail = email.Length > 100 ? email[..100] : email;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@email", MySqlDbType.VarChar, 100).Value = trimmedEmail;
        command.Parameters.Add("@passwordHash", MySqlDbType.VarChar, 256).Value = passwordHash;

        var idObj = await command.ExecuteScalarAsync();
        var id = Convert.ToInt32(idObj);

        return new UserRecord(id, username, trimmedEmail);
    }

    public async Task<(bool Success, UserRecord? User)> VerifyLoginAsync(string username, string password)
    {
        const string sql = """
            SELECT UserID, Username, Email, PasswordHash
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
            reader.GetString("Email"));

        var verified = PasswordHasher.VerifyPassword(password, storedHash);
        return (verified, verified ? user : null);
    }

    public async Task<List<UserRecord>> GetUsersAsync()
    {
        const string sql = """
            SELECT UserID, Username, Email
            FROM Users
            ORDER BY UserID DESC;
            """;

        var result = new List<UserRecord>();

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new UserRecord(
                reader.GetInt32("UserID"),
                reader.GetString("Username"),
                reader.GetString("Email")
            ));
        }

        return result;
    }

    public async Task<List<UserRecord>> SearchUsersAsync(string searchTerm, int maxResults)
    {
        const string sql = """
            SELECT UserID, Username, Email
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

        while (await reader.ReadAsync())
        {
            result.Add(new UserRecord(
                reader.GetInt32("UserID"),
                reader.GetString("Username"),
                reader.GetString("Email")
            ));
        }

        return result;
    }

    private static async Task<bool> TableExistsAsync(MySqlConnection connection, string tableName)
    {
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

    private static async Task<bool> ColumnExistsAsync(MySqlConnection connection, string tableName, string columnName)
    {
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

    private static string EscapeLikePattern(string input)
    {
        return input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }
}
