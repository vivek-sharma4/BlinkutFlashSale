IF DB_ID(N'InventoryDb') IS NULL CREATE DATABASE InventoryDb;
GO
USE InventoryDb;
GO
CREATE TABLE dbo.Stock (
    StoreId NVARCHAR(100) NOT NULL,
    ProductId NVARCHAR(100) NOT NULL,
    TotalStock INT NOT NULL,
    ReservedStock INT NOT NULL CONSTRAINT DF_Stock_Reserved DEFAULT 0,
    SoldStock INT NOT NULL CONSTRAINT DF_Stock_Sold DEFAULT 0,
    Version BIGINT NOT NULL CONSTRAINT DF_Stock_Version DEFAULT 0,
    UpdatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Stock_Updated DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Stock PRIMARY KEY(StoreId, ProductId),
    CONSTRAINT CK_Stock_NonNegative CHECK
      (TotalStock >= 0 AND ReservedStock >= 0 AND SoldStock >= 0 AND ReservedStock + SoldStock <= TotalStock)
);
GO
CREATE TABLE dbo.Reservations (
    ReservationId VARCHAR(32) NOT NULL CONSTRAINT PK_Reservations PRIMARY KEY,
    StoreId NVARCHAR(100) NOT NULL,
    ProductId NVARCHAR(100) NOT NULL,
    Qty INT NOT NULL CHECK(Qty > 0),
    Status VARCHAR(20) NOT NULL CHECK(Status IN ('RESERVED','CONFIRMED','RELEASED','EXPIRED')),
    ExpiresAtUtc DATETIME2(3) NOT NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL,
    UpdatedAtUtc DATETIME2(3) NULL
);
CREATE INDEX IX_Reservations_Expiry ON dbo.Reservations(Status, ExpiresAtUtc) INCLUDE(StoreId, ProductId, Qty);
GO
CREATE TABLE dbo.OutboxMessages (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    EventId UNIQUEIDENTIFIER NOT NULL UNIQUE,
    EventType NVARCHAR(200) NOT NULL,
    AggregateId NVARCHAR(250) NOT NULL,
    AggregateVersion BIGINT NOT NULL,
    Payload NVARCHAR(MAX) NOT NULL,
    OccurredAtUtc DATETIME2(3) NOT NULL,
    PublishedAtUtc DATETIME2(3) NULL,
    Attempts INT NOT NULL CONSTRAINT DF_Outbox_Attempts DEFAULT 0
);
CREATE INDEX IX_Outbox_Unpublished ON dbo.OutboxMessages(PublishedAtUtc, Id);
GO
CREATE OR ALTER PROCEDURE dbo.SeedStock
 @StoreId NVARCHAR(100), @ProductId NVARCHAR(100), @TotalStock INT
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @TotalStock < 0 THROW 50001, 'Stock cannot be negative.', 1;
 BEGIN TRANSACTION;
 UPDATE dbo.Stock WITH (UPDLOCK, SERIALIZABLE)
 SET TotalStock=@TotalStock, ReservedStock=0, SoldStock=0, Version=Version+1, UpdatedAtUtc=SYSUTCDATETIME()
 WHERE StoreId=@StoreId AND ProductId=@ProductId;
 IF @@ROWCOUNT=0 INSERT dbo.Stock(StoreId,ProductId,TotalStock) VALUES(@StoreId,@ProductId,@TotalStock);
 COMMIT;
END;
GO
