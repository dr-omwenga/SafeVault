using SafeVault.Data;
using SafeVault.Models;
using System.Text;

namespace SafeVault.Security;

public static class RoleAuthorization {
    public static async Task<(bool Authorized, IResult? Error, UserRecord? User)>
        AuthorizeAsync(
            HttpRequest request,
            ISafeVaultRepository repository,
            params string[] allowedRoles) {
        if (!TryReadBasicCredentials(request, out var username, out var password)) {
            return (
                false,
                Results.Unauthorized(),
                null);
        }

        if (!InputValidator.TryNormalizeUsername(
                username,
                out var normalizedUsername,
                out _)) {
            return (false, Results.Unauthorized(), null);
        }

        if (!InputValidator.TryValidateCredentialInput(
                username,
                password,
                out _)) {
            return (false, Results.Unauthorized(), null);
        }

        var (success, user) = await repository.VerifyLoginAsync(
            normalizedUsername,
            password);

        if (!success || user is null) {
            return (false, Results.Unauthorized(), null);
        }

        if (allowedRoles.Length > 0 &&
            !allowedRoles.Contains(user.Role, StringComparer.OrdinalIgnoreCase)) {
            return (
                false,
                Results.StatusCode(StatusCodes.Status403Forbidden),
                user);
        }

        return (true, null, user);
    }

    private static bool TryReadBasicCredentials(
        HttpRequest request,
        out string username,
        out string password) {
        username = string.Empty;
        password = string.Empty;

        if (!request.Headers.TryGetValue("Authorization", out var rawAuth)) {
            return false;
        }

        var authHeader = rawAuth.ToString();
        const string basicPrefix = "Basic ";
        if (!authHeader.StartsWith(basicPrefix, StringComparison.OrdinalIgnoreCase)) {
            return false;
        }

        var encoded = authHeader[basicPrefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(encoded)) {
            return false;
        }

        string decoded;
        try {
            var bytes = Convert.FromBase64String(encoded);
            decoded = Encoding.UTF8.GetString(bytes);
        }
        catch {
            return false;
        }

        var separator = decoded.IndexOf(':', StringComparison.Ordinal);
        if (separator <= 0 || separator == decoded.Length - 1) {
            return false;
        }

        username = decoded[..separator];
        password = decoded[(separator + 1)..];
        return true;
    }
}
