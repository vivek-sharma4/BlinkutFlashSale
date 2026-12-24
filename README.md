<<<<<<< HEAD
# Blinkut Flash Sale – Inventory API starter

This is the first implementation slice, not the complete challenge submission.

## Included
- .NET 10 Minimal API
- Dapper + SQL Server
- Atomic conditional stock reservation
- Reservation confirm/release transitions
- Outbox rows written in the same SQL transaction
- Evaluation setup endpoint disabled by default

## Run
1. Execute `database/scripts/001_inventory_schema.sql` against SQL Server.
2. Set `ConnectionStrings:Inventory` in appsettings or environment.
3. Set `Evaluation__Enabled=true` only in the evaluation deployment.
4. Run:
   `dotnet restore src/Services/Inventory/Blinkut.Inventory.Api/Blinkut.Inventory.Api.csproj`
   `dotnet run --project src/Services/Inventory/Blinkut.Inventory.Api/Blinkut.Inventory.Api.csproj`

## Reserve
POST `/api/cart/reserve`
```json
{"store_id":"store-001","product_id":"product-001","qty":1}
```

## Still to implement
JWT/token validation, exact evaluation token semantics, expiry worker, outbox publisher, RabbitMQ consumers, Checkout/Payment saga, Catalog read model, Redis waiting room/cache, rate limiting, notification worker, observability, k6 load test, deployment and integration tests.
=======
# BlinkutFlashSale
>>>>>>> 7c5d3fbf891cfd38bfdd696577e9eea31df9d3a2
