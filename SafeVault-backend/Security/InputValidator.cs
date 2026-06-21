using System.Text.RegularExpressions;

namespace SafeVault.Security;

public static partial class InputValidator {
    public static bool TryNormalizeUsername(string? input, out string username, out string error) {
        username = (input ?? string.Empty).Trim();
        if (username.Length is < 3 or > 100) {
            error = "Username must be between 3 and 100 characters.";
            return false;
        }

        if (!UsernameRegex().IsMatch(username)) {
            error = "Username can contain only letters, numbers, dot, underscore, or hyphen.";
            return false;
        }

        if (ContainsDangerousMarkup(username)) {
            error = "Username contains disallowed characters.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static bool TryNormalizeEmail(string? input, out string email, out string error) {
        email = (input ?? string.Empty).Trim();
        if (email.Length is 0 or > 100) {
            error = "Email is required and must be at most 100 characters.";
            return false;
        }

        if (ContainsDangerousMarkup(email)) {
            error = "Email contains disallowed characters.";
            return false;
        }

        try {
            _ = new System.Net.Mail.MailAddress(email);
        }
        catch {
            error = "Email format is invalid.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static bool TryNormalizeSearchTerm(string? input, out string searchTerm, out string error) {
        searchTerm = (input ?? string.Empty).Trim();
        if (searchTerm.Length is 0 or > 100) {
            error = "Search term must be between 1 and 100 characters.";
            return false;
        }

        if (ContainsDangerousMarkup(searchTerm)) {
            error = "Search term contains disallowed characters.";
            return false;
        }

        if (ContainsSuspiciousSql(searchTerm)) {
            error = "Search term contains suspicious SQL patterns.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static bool TryValidateCredentialInput(string? usernameOrEmail, string? password, out string error) {
        var credentialIdentifier = (usernameOrEmail ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(credentialIdentifier) || credentialIdentifier.Length > 100) {
            error = "Credential identifier is required and must be at most 100 characters.";
            return false;
        }

        if (ContainsDangerousMarkup(credentialIdentifier)) {
            error = "Credential identifier contains disallowed characters.";
            return false;
        }

        if (ContainsSuspiciousSql(credentialIdentifier)) {
            error = "Credential identifier contains suspicious SQL patterns.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128) {
            error = "Password must be between 8 and 128 characters.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static bool TryNormalizeRole(string? input, out string role, out string error) {
        role = (input ?? "user").Trim().ToLowerInvariant();
        if (role is not ("admin" or "user")) {
            error = "Role must be either 'admin' or 'user'.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex("<\\s*script|javascript:|on[a-z]+\\s*=|[<>]", RegexOptions.IgnoreCase)]
    private static partial Regex DangerousMarkupRegex();

    [GeneratedRegex("('|--|;|/\\*|\\*/|\\b(OR|AND|UNION|DROP|SELECT|INSERT|DELETE|UPDATE|EXEC)\\b)", RegexOptions.IgnoreCase)]
    private static partial Regex SuspiciousSqlRegex();

    private static bool ContainsDangerousMarkup(string input) {
        return DangerousMarkupRegex().IsMatch(input);
    }

    private static bool ContainsSuspiciousSql(string input) {
        return SuspiciousSqlRegex().IsMatch(input);
    }
}