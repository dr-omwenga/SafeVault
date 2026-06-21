namespace SafeVault.Endpoints;

public static class UserEndpoints {
    public static IEndpointRouteBuilder MapUserEndpoints(
        this IEndpointRouteBuilder app) {
        app.MapSubmitEndpoints();
        app.MapUsersEndpoints();
        app.MapAuthEndpoints();

        return app;
    }
}