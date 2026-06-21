using SafeVault.Data;
using SafeVault.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SafeVaultDb")
    ?? throw new InvalidOperationException("Missing connection string: ConnectionStrings:SafeVaultDb");

var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Select(origin => origin.Trim())
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray()
    ?? [];

var allowedOrigins = configuredOrigins.Length > 0
    ? configuredOrigins
    : ["http://127.0.0.1:5500", "http://localhost:5500"];

builder.Services.AddSingleton<ISafeVaultRepository>(_ => new SafeVaultRepository(connectionString));
builder.Services.AddCors(options => {
    options.AddPolicy("Frontend", policy => {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

await using (var startupScope = app.Services.CreateAsyncScope()) {
    var repository = startupScope.ServiceProvider.GetRequiredService<ISafeVaultRepository>();
    await repository.EnsureSchemaAsync();
}

app.UseCors("Frontend");

var api = app.MapGroup("/api");
api.MapUserEndpoints();

app.Run();