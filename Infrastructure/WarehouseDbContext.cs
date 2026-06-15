using Microsoft.EntityFrameworkCore;
using WarehouseLeftoversWeb.Domain;

namespace WarehouseLeftoversWeb.Infrastructure;

public class WarehouseDbContext : DbContext
{
    public WarehouseDbContext(DbContextOptions<WarehouseDbContext> options)
        : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.HasKey(p => p.Id);
        product.Property(p => p.Sku).HasMaxLength(64).IsRequired();
        product.HasIndex(p => p.Sku).IsUnique();
        product.Property(p => p.Name).HasMaxLength(256).IsRequired();
    }
}