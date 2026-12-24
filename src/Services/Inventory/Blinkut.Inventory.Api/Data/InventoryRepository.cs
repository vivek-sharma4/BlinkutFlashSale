using System.Data;
using Dapper;

namespace Blinkut.Inventory.Api.Data;

public sealed class InventoryRepository(SqlConnectionFactory factory) : IInventoryRepository
{
    public async Task SeedStockAsync(string storeId, string productId, int stock)
    {
        using var db = factory.Create();
        await db.ExecuteAsync("dbo.SeedStock",
            new { StoreId = storeId, ProductId = productId, TotalStock = stock },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<string?> ReserveAsync(string storeId, string productId, int qty, TimeSpan ttl)
    {
        using var db = factory.Create();
        db.Open();
        using var tx = db.BeginTransaction(IsolationLevel.ReadCommitted);
        try
        {
            // The conditional UPDATE is the atomic stock-allocation gate.
            var affected = await db.ExecuteAsync("""
                UPDATE dbo.Stock WITH (UPDLOCK, ROWLOCK)
                SET ReservedStock = ReservedStock + @Qty,
                    Version = Version + 1,
                    UpdatedAtUtc = SYSUTCDATETIME()
                WHERE StoreId = @StoreId AND ProductId = @ProductId
                  AND TotalStock - ReservedStock - SoldStock >= @Qty;
                """, new { StoreId = storeId, ProductId = productId, Qty = qty }, tx);

            if (affected != 1) { tx.Rollback(); return null; }

            var id = Guid.NewGuid().ToString("N");
            await db.ExecuteAsync("""
                INSERT dbo.Reservations
                    (ReservationId, StoreId, ProductId, Qty, Status, ExpiresAtUtc, CreatedAtUtc)
                VALUES
                    (@Id, @StoreId, @ProductId, @Qty, 'RESERVED',
                     DATEADD(SECOND, @Ttl, SYSUTCDATETIME()), SYSUTCDATETIME());

                INSERT dbo.OutboxMessages
                    (EventId, EventType, AggregateId, AggregateVersion, Payload, OccurredAtUtc)
                SELECT @EventId, 'InventoryReserved', CONCAT(@StoreId, ':', @ProductId), s.Version,
                       (SELECT @Id AS reservation_id, @StoreId AS store_id,
                               @ProductId AS product_id, @Qty AS qty FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                       SYSUTCDATETIME()
                FROM dbo.Stock s WHERE s.StoreId = @StoreId AND s.ProductId = @ProductId;
                """, new { Id = id, StoreId = storeId, ProductId = productId, Qty = qty,
                    Ttl = (int)ttl.TotalSeconds, EventId = Guid.NewGuid() }, tx);
            tx.Commit();
            return id;
        }
        catch { tx.Rollback(); throw; }
    }

    public Task<bool> ConfirmAsync(string reservationId) => TransitionAsync(reservationId, "CONFIRMED");
    public Task<bool> ReleaseAsync(string reservationId) => TransitionAsync(reservationId, "RELEASED");

    private async Task<bool> TransitionAsync(string reservationId, string target)
    {
        using var db = factory.Create();
        db.Open();
        using var tx = db.BeginTransaction(IsolationLevel.ReadCommitted);
        try
        {
            var r = await db.QuerySingleOrDefaultAsync<ReservationRow>("""
                SELECT ReservationId, StoreId, ProductId, Qty, Status, ExpiresAtUtc
                FROM dbo.Reservations WITH (UPDLOCK, ROWLOCK)
                WHERE ReservationId = @Id;
                """, new { Id = reservationId }, tx);

            if (r is null || r.Status != "RESERVED" ||
                (target == "CONFIRMED" && r.ExpiresAtUtc <= DateTime.UtcNow))
            { tx.Rollback(); return false; }

            var eventType = target == "CONFIRMED" ? "InventoryConfirmed" : "InventoryReleased";
            var stockSql = target == "CONFIRMED"
                ? "UPDATE dbo.Stock SET ReservedStock=ReservedStock-@Qty, SoldStock=SoldStock+@Qty, Version=Version+1, UpdatedAtUtc=SYSUTCDATETIME() WHERE StoreId=@StoreId AND ProductId=@ProductId AND ReservedStock>=@Qty;"
                : "UPDATE dbo.Stock SET ReservedStock=ReservedStock-@Qty, Version=Version+1, UpdatedAtUtc=SYSUTCDATETIME() WHERE StoreId=@StoreId AND ProductId=@ProductId AND ReservedStock>=@Qty;";

            var changed = await db.ExecuteAsync("""
                UPDATE dbo.Reservations SET Status=@Target, UpdatedAtUtc=SYSUTCDATETIME()
                WHERE ReservationId=@Id AND Status='RESERVED';
                """ + stockSql, new { Target = target, Id = reservationId, r.StoreId, r.ProductId, r.Qty }, tx);

            if (changed != 2) { tx.Rollback(); return false; }

            await db.ExecuteAsync("""
                INSERT dbo.OutboxMessages(EventId, EventType, AggregateId, AggregateVersion, Payload, OccurredAtUtc)
                SELECT @EventId, @EventType, CONCAT(@StoreId, ':', @ProductId), Version,
                       (SELECT @Id AS reservation_id, @StoreId AS store_id,
                               @ProductId AS product_id, @Qty AS qty FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                       SYSUTCDATETIME()
                FROM dbo.Stock WHERE StoreId=@StoreId AND ProductId=@ProductId;
                """, new { EventId = Guid.NewGuid(), EventType = eventType, Id = reservationId,
                    r.StoreId, r.ProductId, r.Qty }, tx);
            tx.Commit();
            return true;
        }
        catch { tx.Rollback(); throw; }
    }

    private sealed class ReservationRow
    {
        public string ReservationId { get; init; } = "";
        public string StoreId { get; init; } = "";
        public string ProductId { get; init; } = "";
        public int Qty { get; init; }
        public string Status { get; init; } = "";
        public DateTime ExpiresAtUtc { get; init; }
    }
}
