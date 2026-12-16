using Microsoft.EntityFrameworkCore;

namespace Maintenance.Api;

public sealed class MaintenanceDbContext(DbContextOptions<MaintenanceDbContext> options) : DbContext(options)
{
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Asset>(entity =>
        {
            entity.HasIndex(asset => asset.Code).IsUnique();
            entity.Property(asset => asset.Code).HasMaxLength(40).IsRequired();
            entity.Property(asset => asset.Name).HasMaxLength(160).IsRequired();
            entity.Property(asset => asset.Location).HasMaxLength(160).IsRequired();
            entity.Property(asset => asset.Criticality).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.Property(order => order.Title).HasMaxLength(160).IsRequired();
            entity.Property(order => order.Description).HasMaxLength(2000).IsRequired();
            entity.Property(order => order.Priority).HasMaxLength(20).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(20).IsRequired();
            entity.Property(order => order.AssignedTo).HasMaxLength(120).IsRequired();
            entity.Property(order => order.FailureCause).HasMaxLength(1000).IsRequired();
            entity.Property(order => order.ActionTaken).HasMaxLength(2000).IsRequired();
            entity.HasOne(order => order.Asset).WithMany(asset => asset.WorkOrders)
                .HasForeignKey(order => order.AssetId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(order => new { order.AssetId, order.CreatedAt });
        });
    }
}
