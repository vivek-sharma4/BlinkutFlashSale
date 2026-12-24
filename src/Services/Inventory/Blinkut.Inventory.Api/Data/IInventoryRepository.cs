namespace Blinkut.Inventory.Api.Data;

public interface IInventoryRepository
{
    Task SeedStockAsync(string storeId, string productId, int stock);
    Task<string?> ReserveAsync(string storeId, string productId, int qty, TimeSpan ttl);
    Task<bool> ConfirmAsync(string reservationId);
    Task<bool> ReleaseAsync(string reservationId);
}
