using SafeVault.Data;
using SafeVault.Models;
using SafeVault.Security;
using System.Text.Json;

namespace SafeVault.Endpoints;

public static class AuthEndpoints {
    public static IEndpointRouteBuilder MapAuthEndpoints(
        this IEndpointRouteBuilder app) {
        app.MapPost(
            "/auth/register",
            async (HttpRequest request, ISafeVaultRepository repository) => {
                RegisterRequest? body;
                try {
                    body = await request.ReadFromJsonAsync<RegisterRequest>();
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

                if (!InputValidator.TryNormalizeUsername(
                        body.Username,
                        out var username,
                        out var usernameError)) {
                    return Results.BadRequest(new {
                        Message = usernameError
                    });
                }

                if (!InputValidator.TryNormalizeEmail(
                        body.Email,
                        out var email,
                        out var emailError)) {
                    return Results.BadRequest(new {
                        Message = emailError
                    });
                }

                if (!InputValidator.TryValidateCredentialInput(
                        body.Username,
                        body.Password,
                        out var credError)) {
                    return Results.BadRequest(new {
                        Message = credError
                    });
                }

                if (!InputValidator.TryNormalizeRole(
                        body.Role,
                        out var requestedRole,
                        out var roleError)) {
                    return Results.BadRequest(new {
                        Message = roleError
                    });
                }

                var identityInUse = await repository.IsUsernameOrEmailInUseAsync(
                    username,
                    email);
                if (identityInUse) {
                    return Results.Conflict(new {
                        Message = "Username or email is already in use."
                    });
                }

                var role = "user";
                if (requestedRole == "admin") {
                    // Allow a single bootstrap path for the first admin only.
                    var adminExists = await repository.HasAnyAdminAsync();
                    if (adminExists) {
                        return Results.StatusCode(StatusCodes.Status403Forbidden);
                    }

                    role = "admin";
                }

                var passwordHash = PasswordHasher.HashPassword(body.Password);
                var saved = await repository.RegisterUserAsync(
                    username,
                    email,
                    passwordHash,
                    role);

                return Results.Ok(new {
                    Message = "Registration successful.",
                    User = saved
                });
            });

        app.MapPost(
            "/auth/login",
            async (HttpRequest request, ISafeVaultRepository repository) => {
                LoginRequest? body;
                try {
                    body = await request.ReadFromJsonAsync<LoginRequest>();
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

                if (!InputValidator.TryValidateCredentialInput(
                        body.Username,
                        body.Password,
                        out var credError)) {
                    return Results.BadRequest(new {
                        Message = credError
                    });
                }

                if (!InputValidator.TryNormalizeUsername(
                        body.Username,
                        out var username,
                        out var usernameError)) {
                    return Results.BadRequest(new {
                        Message = usernameError
                    });
                }

                var (success, user) = await repository.VerifyLoginAsync(
                    username,
                    body.Password);

                if (!success) {
                    return Results.Unauthorized();
                }

                return Results.Ok(new {
                    Message = "Login successful.",
                    User = user
                });
            });

        return app;
    }
}