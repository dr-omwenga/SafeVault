using SafeVault.Data;
using SafeVault.Models;
using SafeVault.Security;
using System.Text.Json;

namespace SafeVault.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/submit", async (HttpRequest request, ISafeVaultRepository repository) =>
        {
            var parseResult = await ReadUserFormAsync(request);
            if (parseResult.Error is not null)
            {
                return Results.BadRequest(new { Message = parseResult.Error });
            }

            if (parseResult.Form is null)
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var form = parseResult.Form;

            if (!InputValidator.TryNormalizeUsername(form.Username, out var username, out var usernameError))
            {
                return Results.BadRequest(new { Message = usernameError });
            }

            if (!InputValidator.TryNormalizeEmail(form.Email, out var email, out var emailError))
            {
                return Results.BadRequest(new { Message = emailError });
            }

            var saved = await repository.AddUserAsync(username, email);

            return Results.Ok(new
            {
                Message = "Form submitted successfully.",
                User = saved
            });
        });

        app.MapGet("/users", async (ISafeVaultRepository repository) =>
        {
            var users = await repository.GetUsersAsync();
            return Results.Ok(users);
        });

        app.MapGet("/users/search", async (string? q, ISafeVaultRepository repository) =>
        {
            if (!InputValidator.TryNormalizeSearchTerm(q, out var searchTerm, out var searchError))
            {
                return Results.BadRequest(new { Message = searchError });
            }

            var users = await repository.SearchUsersAsync(searchTerm, maxResults: 50);
            return Results.Ok(users);
        });

        app.MapPost("/register", async (HttpRequest request, ISafeVaultRepository repository) =>
        {
            RegisterRequest? body;
            try
            {
                body = await request.ReadFromJsonAsync<RegisterRequest>();
            }
            catch (JsonException)
            {
                return Results.BadRequest(new { Message = "Malformed JSON payload." });
            }

            if (body is null)
                return Results.BadRequest(new { Message = "Request body is required." });

            if (!InputValidator.TryNormalizeUsername(body.Username, out var username, out var usernameError))
                return Results.BadRequest(new { Message = usernameError });

            if (!InputValidator.TryNormalizeEmail(body.Email, out var email, out var emailError))
                return Results.BadRequest(new { Message = emailError });

            // Validates length and rejects dangerous patterns in both username and password.
            if (!InputValidator.TryValidateCredentialInput(body.Username, body.Password, out var credError))
                return Results.BadRequest(new { Message = credError });

            var passwordHash = PasswordHasher.HashPassword(body.Password);
            var saved = await repository.RegisterUserAsync(username, email, passwordHash);

            return Results.Ok(new { Message = "Registration successful.", User = saved });
        });

        app.MapPost("/login", async (HttpRequest request, ISafeVaultRepository repository) =>
        {
            LoginRequest? body;
            try
            {
                body = await request.ReadFromJsonAsync<LoginRequest>();
            }
            catch (JsonException)
            {
                return Results.BadRequest(new { Message = "Malformed JSON payload." });
            }

            if (body is null)
                return Results.BadRequest(new { Message = "Request body is required." });

            if (!InputValidator.TryValidateCredentialInput(body.Username, body.Password, out var credError))
                return Results.BadRequest(new { Message = credError });

            var (success, user) = await repository.VerifyLoginAsync(body.Username, body.Password);

            // Return the same generic message for both "user not found" and "wrong password"
            // to prevent username enumeration.
            if (!success)
                return Results.Unauthorized();

            return Results.Ok(new { Message = "Login successful.", User = user });
        });

        return app;
    }

    private static async Task<(UserForm? Form, string? Error)> ReadUserFormAsync(HttpRequest request)
    {
        if (request.HasFormContentType)
        {
            var posted = await request.ReadFormAsync();
            return (new UserForm
            {
                Username = posted["username"].ToString(),
                Email = posted["email"].ToString()
            }, null);
        }

        if (request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
        {
            try
            {
                var parsed = await request.ReadFromJsonAsync<UserForm>();
                return (parsed, null);
            }
            catch (JsonException)
            {
                return (null, "Malformed JSON payload.");
            }
        }

        return (null, null);
    }
}
