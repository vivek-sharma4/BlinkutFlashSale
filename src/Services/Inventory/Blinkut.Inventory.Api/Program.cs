using Blinkut.Inventory.Api;
using Blinkut.Inventory.Api.Contracts;
using Blinkut.Inventory.Api.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "inventory" }));

app.MapPost("/api/eval/setup", async (EvalSetupRequest request, IInventoryService inventory, IConfiguration config) =>
{
    if (!config.GetValue<bool>("Evaluation:Enabled")) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(request.StoreId) || string.IsNullOrWhiteSpace(request.ProductId) ||
        request.Stock < 0 || request.Users < 1 || request.Users > 5000)
        return Results.BadRequest(new { error = "Invalid setup request." });

    await inventory.SeedStockAsync(request.StoreId, request.ProductId, request.Stock);
    var users = Enumerable.Range(1, request.Users).Select(i => new {
        id = $"eval-user-{i}", token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))
    });
    return Results.Ok(new { users });
});

app.MapPost("/api/cart/reserve", async (ReserveRequest request, IInventoryService inventory) =>
{
    if (string.IsNullOrWhiteSpace(request.StoreId) || string.IsNullOrWhiteSpace(request.ProductId) || request.Qty <= 0)
        return Results.BadRequest(new { error = "store_id, product_id and positive qty are required." });
    var id = await inventory.ReserveAsync(request.StoreId, request.ProductId, request.Qty);
    return id is null ? Results.Conflict(new { error = "Insufficient stock." }) : Results.Ok(new { reservation_id = id });
});

app.MapPost("/api/inventory/{reservationId}/confirm", async (string reservationId, IInventoryService inventory) =>
    await inventory.ConfirmAsync(reservationId) ? Results.NoContent() : Results.Conflict());

app.MapPost("/api/inventory/{reservationId}/release", async (string reservationId, IInventoryService inventory) =>
    await inventory.ReleaseAsync(reservationId) ? Results.NoContent() : Results.Conflict());

app.Run();
public partial class Program;
