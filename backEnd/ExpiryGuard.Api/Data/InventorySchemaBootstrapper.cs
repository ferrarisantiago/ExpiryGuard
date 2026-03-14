using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Data;

public sealed class InventorySchemaBootstrapper(ExpiryGuardDbContext dbContext)
{
    private static readonly string[] Commands =
    [
        """
        IF OBJECT_ID(N'[dbo].[Suppliers]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[Suppliers]
            (
                [Id] UNIQUEIDENTIFIER NOT NULL,
                [Name] NVARCHAR(200) NOT NULL,
                [ContactName] NVARCHAR(200) NOT NULL,
                [Email] NVARCHAR(256) NOT NULL CONSTRAINT [DF_Suppliers_Email] DEFAULT N'',
                [Phone] NVARCHAR(64) NOT NULL CONSTRAINT [DF_Suppliers_Phone] DEFAULT N'',
                [IsDeleted] BIT NOT NULL CONSTRAINT [DF_Suppliers_IsDeleted] DEFAULT 0,
                [DeletedAtUtc] DATETIME2 NULL,
                [CreatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_Suppliers_CreatedAtUtc] DEFAULT SYSUTCDATETIME(),
                [UpdatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_Suppliers_UpdatedAtUtc] DEFAULT SYSUTCDATETIME(),
                CONSTRAINT [PK_Suppliers] PRIMARY KEY ([Id])
            );
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[Products]
            (
                [Id] UNIQUEIDENTIFIER NOT NULL,
                [Name] NVARCHAR(200) NOT NULL,
                [Category] NVARCHAR(120) NOT NULL,
                [SupplierId] UNIQUEIDENTIFIER NOT NULL,
                [UnitPrice] DECIMAL(18, 2) NOT NULL,
                [ShelfLifeDays] INT NOT NULL,
                [IsActive] BIT NOT NULL CONSTRAINT [DF_Products_IsActive] DEFAULT 1,
                [IsDeleted] BIT NOT NULL CONSTRAINT [DF_Products_IsDeleted] DEFAULT 0,
                [DeletedAtUtc] DATETIME2 NULL,
                [CreatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_Products_CreatedAtUtc] DEFAULT SYSUTCDATETIME(),
                [UpdatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_Products_UpdatedAtUtc] DEFAULT SYSUTCDATETIME(),
                CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
                CONSTRAINT [FK_Products_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [dbo].[Suppliers]([Id])
            );
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Batches]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[Batches]
            (
                [Id] UNIQUEIDENTIFIER NOT NULL,
                [ProductId] UNIQUEIDENTIFIER NOT NULL,
                [BatchNumber] NVARCHAR(80) NOT NULL,
                [ManufactureDate] DATE NOT NULL,
                [ExpirationDate] DATE NOT NULL,
                [Quantity] INT NOT NULL,
                [UnitCost] DECIMAL(18, 2) NOT NULL,
                [IsDeleted] BIT NOT NULL CONSTRAINT [DF_Batches_IsDeleted] DEFAULT 0,
                [DeletedAtUtc] DATETIME2 NULL,
                [CreatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_Batches_CreatedAtUtc] DEFAULT SYSUTCDATETIME(),
                [UpdatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_Batches_UpdatedAtUtc] DEFAULT SYSUTCDATETIME(),
                CONSTRAINT [PK_Batches] PRIMARY KEY ([Id]),
                CONSTRAINT [FK_Batches_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id])
            );
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[BatchAlerts]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[BatchAlerts]
            (
                [Id] UNIQUEIDENTIFIER NOT NULL,
                [BatchId] UNIQUEIDENTIFIER NOT NULL,
                [AlertType] NVARCHAR(32) NOT NULL,
                [CreatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_BatchAlerts_CreatedAtUtc] DEFAULT SYSUTCDATETIME(),
                [UpdatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_BatchAlerts_UpdatedAtUtc] DEFAULT SYSUTCDATETIME(),
                CONSTRAINT [PK_BatchAlerts] PRIMARY KEY ([Id]),
                CONSTRAINT [FK_BatchAlerts_Batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [dbo].[Batches]([Id])
            );
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[StockMovements]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[StockMovements]
            (
                [Id] UNIQUEIDENTIFIER NOT NULL,
                [BatchId] UNIQUEIDENTIFIER NOT NULL,
                [MovementType] NVARCHAR(32) NOT NULL,
                [Quantity] INT NOT NULL,
                [CreatedAtUtc] DATETIME2 NOT NULL CONSTRAINT [DF_StockMovements_CreatedAtUtc] DEFAULT SYSUTCDATETIME(),
                [CreatedBy] NVARCHAR(128) NOT NULL,
                [Notes] NVARCHAR(500) NULL,
                CONSTRAINT [PK_StockMovements] PRIMARY KEY ([Id]),
                CONSTRAINT [FK_StockMovements_Batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [dbo].[Batches]([Id])
            );
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_SupplierId' AND object_id = OBJECT_ID(N'[dbo].[Products]'))
        BEGIN
            CREATE INDEX [IX_Products_SupplierId] ON [dbo].[Products] ([SupplierId]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Batches]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Batches_ProductId' AND object_id = OBJECT_ID(N'[dbo].[Batches]'))
        BEGIN
            CREATE INDEX [IX_Batches_ProductId] ON [dbo].[Batches] ([ProductId]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[BatchAlerts]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BatchAlerts_BatchId' AND object_id = OBJECT_ID(N'[dbo].[BatchAlerts]'))
        BEGIN
            CREATE UNIQUE INDEX [IX_BatchAlerts_BatchId] ON [dbo].[BatchAlerts] ([BatchId]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[BatchAlerts]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BatchAlerts_UpdatedAtUtc' AND object_id = OBJECT_ID(N'[dbo].[BatchAlerts]'))
        BEGIN
            CREATE INDEX [IX_BatchAlerts_UpdatedAtUtc] ON [dbo].[BatchAlerts] ([UpdatedAtUtc]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[StockMovements]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockMovements_BatchId' AND object_id = OBJECT_ID(N'[dbo].[StockMovements]'))
        BEGIN
            CREATE INDEX [IX_StockMovements_BatchId] ON [dbo].[StockMovements] ([BatchId]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[StockMovements]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockMovements_CreatedAtUtc' AND object_id = OBJECT_ID(N'[dbo].[StockMovements]'))
        BEGIN
            CREATE INDEX [IX_StockMovements_CreatedAtUtc] ON [dbo].[StockMovements] ([CreatedAtUtc]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_UnitPrice_NonNegative')
        BEGIN
            ALTER TABLE [dbo].[Products]
            ADD CONSTRAINT [CK_Products_UnitPrice_NonNegative] CHECK ([UnitPrice] >= 0);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Products]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_ShelfLifeDays_Positive')
        BEGIN
            ALTER TABLE [dbo].[Products]
            ADD CONSTRAINT [CK_Products_ShelfLifeDays_Positive] CHECK ([ShelfLifeDays] > 0);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Batches]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Batches_Quantity_NonNegative')
        BEGIN
            ALTER TABLE [dbo].[Batches]
            ADD CONSTRAINT [CK_Batches_Quantity_NonNegative] CHECK ([Quantity] >= 0);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Batches]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Batches_UnitCost_NonNegative')
        BEGIN
            ALTER TABLE [dbo].[Batches]
            ADD CONSTRAINT [CK_Batches_UnitCost_NonNegative] CHECK ([UnitCost] >= 0);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[Batches]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Batches_Expiration_After_Manufacture')
        BEGIN
            ALTER TABLE [dbo].[Batches]
            ADD CONSTRAINT [CK_Batches_Expiration_After_Manufacture] CHECK ([ExpirationDate] > [ManufactureDate]);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[BatchAlerts]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_BatchAlerts_AlertType_Allowed')
        BEGIN
            ALTER TABLE [dbo].[BatchAlerts]
            ADD CONSTRAINT [CK_BatchAlerts_AlertType_Allowed]
            CHECK ([AlertType] IN (N'Normal', N'Warning', N'Critical', N'Expired'));
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[StockMovements]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StockMovements_Quantity_NonZero')
        BEGIN
            ALTER TABLE [dbo].[StockMovements]
            ADD CONSTRAINT [CK_StockMovements_Quantity_NonZero] CHECK ([Quantity] <> 0);
        END
        """,
        """
        IF OBJECT_ID(N'[dbo].[StockMovements]', N'U') IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StockMovements_MovementType_Allowed')
        BEGIN
            ALTER TABLE [dbo].[StockMovements]
            ADD CONSTRAINT [CK_StockMovements_MovementType_Allowed]
            CHECK ([MovementType] IN (N'Received', N'ManualAdjustment', N'Discarded', N'Consumed'));
        END
        """
    ];

    public async Task EnsureSchemaAsync(CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsSqlServer())
        {
            return;
        }

        foreach (var command in Commands)
        {
            await dbContext.Database.ExecuteSqlRawAsync(command, cancellationToken);
        }
    }
}
