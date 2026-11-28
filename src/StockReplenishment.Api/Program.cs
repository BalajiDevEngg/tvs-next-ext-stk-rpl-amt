using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Data;
using StockReplenishment.Api.ErrorHandling;
using StockReplenishment.Api.Services;
using StockReplenishment.Api.StockChecks;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Replenishment")
    ?? throw new InvalidOperationException("Connection string 'Replenishment' is not configured.");

await using var keepAliveConnection = new SqliteConnection(connectionString);
await keepAliveConnection.OpenAsync();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<ReplenishmentDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IReplenishmentRequestService, ReplenishmentRequestService>();
builder.Services.AddScoped<IStockLocationService, StockLocationService>();
builder.Services.AddStockChecks(builder.Configuration);

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.MapControllers();

await app.RunAsync();
