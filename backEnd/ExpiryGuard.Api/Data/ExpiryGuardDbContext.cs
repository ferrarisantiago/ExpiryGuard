using ExpiryGuard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Data;

public sealed class ExpiryGuardDbContext(DbContextOptions<ExpiryGuardDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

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
    }
}
