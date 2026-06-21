using SafeVault.Data;
using SafeVault.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SafeVaultDb")
    ?? throw new InvalidOperationException("Missing connection string: ConnectionStrings:SafeVaultDb");

builder.Services.AddSingleton<ISafeVaultRepository>(_ => new SafeVaultRepository(connectionString));

var app = builder.Build();

await using (var startupScope = app.Services.CreateAsyncScope())
{
    var repository = startupScope.ServiceProvider.GetRequiredService<ISafeVaultRepository>();
    await repository.EnsureSchemaAsync();
}

app.UseDefaultFiles(new DefaultFilesOptions
{
    DefaultFileNames = { "webform.html" }
});
app.UseStaticFiles();

app.MapUserEndpoints();

app.Run();
