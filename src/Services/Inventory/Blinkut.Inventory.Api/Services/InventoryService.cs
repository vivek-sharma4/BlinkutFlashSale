using Blinkut.Inventory.Api.Data;

namespace Blinkut.Inventory.Api;

public interface IInventoryService
{
    Task SeedStockAsync(string storeId, string productId, int stock);
    Task<string?> ReserveAsync(string storeId, string productId, int qty);
    Task<bool> ConfirmAsync(string reservationId);
    Task<bool> ReleaseAsync(string reservationId);
}

public sealed class InventoryService(IInventoryRepository repository) : IInventoryService
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);
    public Task SeedStockAsync(string storeId, string productId, int stock) => repository.SeedStockAsync(storeId, productId, stock);
    public Task<string?> ReserveAsync(string storeId, string productId, int qty) => repository.ReserveAsync(storeId, productId, qty, Ttl);
    public Task<bool> ConfirmAsync(string reservationId) => repository.ConfirmAsync(reservationId);
    public Task<bool> ReleaseAsync(string reservationId) => repository.ReleaseAsync(reservationId);
}
