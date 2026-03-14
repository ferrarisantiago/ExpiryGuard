using ExpiryGuard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Data;

public sealed class ExpiryGuardDbContext(DbContextOptions<ExpiryGuardDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<BatchAlert> BatchAlerts => Set<BatchAlert>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<AppUser>();

        users.ToTable("Users");
        users.HasKey(x => x.Id);

        users.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(256);

        users.HasIndex(x => x.Email)
            .IsUnique();

        users.Property(x => x.DisplayName)
            .IsRequired()
            .HasMaxLength(128);

        users.Property(x => x.Role)
            .IsRequired()
            .HasMaxLength(64);

        users.Property(x => x.PasswordHash)
            .IsRequired()
            .HasMaxLength(512);

        users.Property(x => x.PasswordSalt)
            .IsRequired()
            .HasMaxLength(256);

        var suppliers = modelBuilder.Entity<Supplier>();

        suppliers.ToTable("Suppliers");
        suppliers.HasKey(x => x.Id);
        suppliers.HasQueryFilter(x => !x.IsDeleted);

        suppliers.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        suppliers.Property(x => x.ContactName)
            .IsRequired()
            .HasMaxLength(200);

        suppliers.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(256);

        suppliers.Property(x => x.Phone)
            .IsRequired()
            .HasMaxLength(64);

        var products = modelBuilder.Entity<Product>();

        products.ToTable("Products", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_Products_UnitPrice_NonNegative", "[UnitPrice] >= 0");
            tableBuilder.HasCheckConstraint("CK_Products_ShelfLifeDays_Positive", "[ShelfLifeDays] > 0");
        });
        products.HasKey(x => x.Id);
        products.HasQueryFilter(x => !x.IsDeleted);
        products.HasIndex(x => x.SupplierId);

        products.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        products.Property(x => x.Category)
            .IsRequired()
            .HasMaxLength(120);

        products.Property(x => x.UnitPrice)
            .HasPrecision(18, 2);

        products.HasOne(x => x.Supplier)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        var batches = modelBuilder.Entity<Batch>();

        batches.ToTable("Batches", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_Batches_Quantity_NonNegative", "[Quantity] >= 0");
            tableBuilder.HasCheckConstraint("CK_Batches_UnitCost_NonNegative", "[UnitCost] >= 0");
            tableBuilder.HasCheckConstraint("CK_Batches_Expiration_After_Manufacture", "[ExpirationDate] > [ManufactureDate]");
        });
        batches.HasKey(x => x.Id);
        batches.HasQueryFilter(x => !x.IsDeleted);
        batches.HasIndex(x => x.ProductId);

        batches.Property(x => x.BatchNumber)
            .IsRequired()
            .HasMaxLength(80);

        batches.Property(x => x.UnitCost)
            .HasPrecision(18, 2);

        batches.HasOne(x => x.Product)
            .WithMany(x => x.Batches)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        var batchAlerts = modelBuilder.Entity<BatchAlert>();

        batchAlerts.ToTable("BatchAlerts", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_BatchAlerts_AlertType_Allowed",
                "[AlertType] IN ('Normal', 'Warning', 'Critical', 'Expired')");
        });
        batchAlerts.HasKey(x => x.Id);
        batchAlerts.HasIndex(x => x.BatchId)
            .IsUnique();
        batchAlerts.HasIndex(x => x.UpdatedAtUtc);

        batchAlerts.Property(x => x.AlertType)
            .IsRequired()
            .HasMaxLength(32);

        batchAlerts.HasOne(x => x.Batch)
            .WithOne(x => x.Alert)
            .HasForeignKey<BatchAlert>(x => x.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var stockMovements = modelBuilder.Entity<StockMovement>();

        stockMovements.ToTable("StockMovements", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_StockMovements_Quantity_NonZero", "[Quantity] <> 0");
            tableBuilder.HasCheckConstraint(
                "CK_StockMovements_MovementType_Allowed",
                "[MovementType] IN ('Received', 'ManualAdjustment', 'Discarded', 'Consumed')");
        });
        stockMovements.HasKey(x => x.Id);
        stockMovements.HasIndex(x => x.BatchId);
        stockMovements.HasIndex(x => x.CreatedAtUtc);

        stockMovements.Property(x => x.MovementType)
            .IsRequired()
            .HasMaxLength(32);

        stockMovements.Property(x => x.CreatedBy)
            .IsRequired()
            .HasMaxLength(128);

        stockMovements.Property(x => x.Notes)
            .HasMaxLength(500);

        stockMovements.HasOne(x => x.Batch)
            .WithMany(x => x.StockMovements)
            .HasForeignKey(x => x.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
