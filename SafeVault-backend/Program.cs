using SafeVault.Data;
using SafeVault.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SafeVaultDb")
    ?? throw new InvalidOperationException("Missing connection string: ConnectionStrings:SafeVaultDb");

builder.Services.AddSingleton<ISafeVaultRepository>(_ => new SafeVaultRepository(connectionString));
builder.Services.AddCors(options => {
    options.AddPolicy("Frontend", policy => {
        policy
            .AllowAnyOrigin()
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