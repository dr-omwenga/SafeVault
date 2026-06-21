using SafeVault.Data;
using SafeVault.Models;
using SafeVault.Security;
using System.Text.Json;

namespace SafeVault.Endpoints;

public static class UsersEndpoints {
    public static IEndpointRouteBuilder MapUsersEndpoints(
        this IEndpointRouteBuilder app) {
        app.MapGet(
            "/users",
            async (HttpRequest request, ISafeVaultRepository repository) => {
                var auth = await RoleAuthorization.AuthorizeAsync(
                    request,
                    repository,
                    "admin");

                if (!auth.Authorized) {
                    return auth.Error!;
                }

                var users = await repository.GetUsersAsync();
                return Results.Ok(users);
            });

        app.MapGet(
            "/users/search",
            async (
                HttpRequest request,
                string? q,
                ISafeVaultRepository repository) => {
                var auth = await RoleAuthorization.AuthorizeAsync(
                    request,
                    repository,
                    "admin");

                if (!auth.Authorized) {
                    return auth.Error!;
                }

                if (!InputValidator.TryNormalizeSearchTerm(
                        q,
                        out var searchTerm,
                        out var searchError)) {
                    return Results.BadRequest(new {
                        Message = searchError
                    });
                }

                var users = await repository.SearchUsersAsync(
                    searchTerm,
                    maxResults: 50);
                return Results.Ok(users);
            });

        app.MapPut(
            "/users/{username}/role",
            async (
                HttpRequest request,
                string username,
                ISafeVaultRepository repository) => {
                var auth = await RoleAuthorization.AuthorizeAsync(
                    request,
                    repository,
                    "admin");

                if (!auth.Authorized) {
                    return auth.Error!;
                }

                if (!InputValidator.TryNormalizeUsername(
                        username,
                        out var normalizedUsername,
                        out var usernameError)) {
                    return Results.BadRequest(new {
                        Message = usernameError
                    });
                }

                UpdateRoleRequest? body;
                try {
                    body = await request.ReadFromJsonAsync<UpdateRoleRequest>();
                }
                catch (JsonException) {
                    return Results.BadRequest(new {
                        Message = "Malformed JSON payload."
                    });
                }

                if (body is null) {
                    return Results.BadRequest(new {
                        Message = "Request body is required."
                    });
                }

                if (!InputValidator.TryNormalizeRole(
                        body.Role,
                        out var role,
                        out var roleError)) {
                    return Results.BadRequest(new {
                        Message = roleError
                    });
                }

                var updated = await repository.UpdateUserRoleAsync(
                    normalizedUsername,
                    role);

                if (!updated) {
                    return Results.NotFound(new {
                        Message = "User not found."
                    });
                }

                return Results.Ok(new {
                    Message = "Role updated successfully.",
                    Username = normalizedUsername,
                    Role = role
                });
            });

        return app;
    }
}