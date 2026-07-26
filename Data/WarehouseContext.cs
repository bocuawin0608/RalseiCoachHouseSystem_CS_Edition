using Microsoft.EntityFrameworkCore;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Data;

public class WarehouseContext : DbContext
{
    public DbSet<Staff> Staff { get; set; }
    public DbSet<Partner> Partners { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Location> Locations { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderDetail> OrderDetails { get; set; }
    public DbSet<StockTransaction> StockTransactions { get; set; }
    public DbSet<WorkAssignment> WorkAssignments { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer("Server=.;Database=WarehouseSystem;User Id=sa;Password=123;TrustServerCertificate=True;");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Staff>(e =>
        {
            e.ToTable("Staff");
            e.HasKey(s => s.StaffId);
        });

        modelBuilder.Entity<Partner>(e =>
        {
            e.ToTable("Partner");
            e.HasKey(p => p.PartnerId);
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("Product");
            e.HasKey(p => p.ProductId);
        });

        modelBuilder.Entity<Location>(e =>
        {
            e.ToTable("Location");
            e.HasKey(l => l.LocationId);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.ToTable("Orders");
            e.HasKey(o => o.OrderId);
        });

        modelBuilder.Entity<OrderDetail>(e =>
        {
            e.ToTable("OrderDetail");
            e.HasKey(od => od.OrderDetailId);
        });

        modelBuilder.Entity<StockTransaction>(e =>
        {
            e.ToTable("StockTransaction");
            e.HasKey(st => st.TransactionId);
        });

        modelBuilder.Entity<WorkAssignment>(e =>
        {
            e.ToTable("WorkAssignment");
            e.HasKey(wa => wa.AssignmentId);
        });
    }
}
