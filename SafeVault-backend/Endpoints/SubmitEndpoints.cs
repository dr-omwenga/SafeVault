using SafeVault.Data;
using SafeVault.Models;
using SafeVault.Security;
using System.Text.Json;

namespace SafeVault.Endpoints;

public static class SubmitEndpoints {
    public static IEndpointRouteBuilder MapSubmitEndpoints(
        this IEndpointRouteBuilder app) {
        app.MapPost("/submissions",
            async (HttpRequest request, ISafeVaultRepository repository) => {
                var parseResult = await ReadUserFormAsync(request);
                if (parseResult.Error is not null) {
                    return Results.BadRequest(new {
                        Message = parseResult.Error
                    });
                }

                if (parseResult.Form is null) {
                    return Results.StatusCode(
                        StatusCodes.Status415UnsupportedMediaType);
                }

                var form = parseResult.Form;

                if (!InputValidator.TryNormalizeUsername(
                        form.Username,
                        out var username,
                        out var usernameError)) {
                    return Results.BadRequest(new {
                        Message = usernameError
                    });
                }

                if (!InputValidator.TryNormalizeEmail(
                        form.Email,
                        out var email,
                        out var emailError)) {
                    return Results.BadRequest(new {
                        Message = emailError
                    });
                }

                var saved = await repository.AddUserAsync(username, email);

                return Results.Ok(new {
                    Message = "Form submitted successfully.",
                    User = saved
                });
            });

        return app;
    }

    private static async Task<(UserForm? Form, string? Error)>
        ReadUserFormAsync(HttpRequest request) {
        if (request.HasFormContentType) {
            var posted = await request.ReadFormAsync();
            return (new UserForm {
                Username = posted["username"].ToString(),
                Email = posted["email"].ToString()
            }, null);
        }

        if (request.ContentType?.Contains(
                "application/json",
                StringComparison.OrdinalIgnoreCase) == true) {
            try {
                var parsed = await request.ReadFromJsonAsync<UserForm>();
                return (parsed, null);
            }
            catch (JsonException) {
                return (null, "Malformed JSON payload.");
            }
        }

        return (null, null);
    }
}