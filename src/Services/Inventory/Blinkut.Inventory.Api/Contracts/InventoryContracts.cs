using System.Text.Json.Serialization;

namespace Blinkut.Inventory.Api.Contracts;

public sealed record ReserveRequest(
    [property: JsonPropertyName("store_id")] string StoreId,
    [property: JsonPropertyName("product_id")] string ProductId,
    [property: JsonPropertyName("qty")] int Qty);

public sealed record EvalSetupRequest(
    [property: JsonPropertyName("store_id")] string StoreId,
    [property: JsonPropertyName("product_id")] string ProductId,
    [property: JsonPropertyName("stock")] int Stock,
    [property: JsonPropertyName("users")] int Users);
