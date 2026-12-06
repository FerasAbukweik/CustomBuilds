using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Persistence.ExtensionMethods;
using CustomBuilds.Persistence.Import;
using CustomBuilds.Security.ExtensionMethods;
using Serilog;

var importCatalogImages = args is ["--import-catalog-images"];
var builder = WebApplication.CreateBuilder(importCatalogImages ? [] : args);
builder.Host.AddApiLogging();
builder.Services.AddApiServices()
    .AddApplicationServices()
    .AddPersistenceServices(builder.Configuration)
    .AddInfrastructureServices(builder.Configuration)
    .AddSecurityServices(builder.Configuration);

await using var app = builder.Build();

if (importCatalogImages)
{
    await using var scope = app.Services.CreateAsyncScope();
    var import = scope.ServiceProvider.GetRequiredService<CatalogImageImport>();
    var linked = await import.RunAsync();
    Console.WriteLine($"Linked catalog images to {linked} database records.");
    return;
}

await app.SeedAdminAsync();

app.UseSerilogRequestLogging();
app.UseApiPipeline();

await app.RunAsync();
