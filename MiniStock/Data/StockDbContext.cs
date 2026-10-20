using System.Data.Entity;
using MiniStock.Models;

namespace MiniStock.Data
{
    public class StockDbContext : DbContext
    {
        public StockDbContext() : base("name=StockDb")
        {
            Configuration.LazyLoadingEnabled = false;
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderLine> OrderLines { get; set; }
        public DbSet<StockMovement> StockMovements { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>()
                .Property(p => p.Price)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Order>()
                .Property(o => o.Total)
                .HasPrecision(18, 2);

            modelBuilder.Entity<OrderLine>()
                .Property(l => l.UnitPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<OrderLine>()
                .HasRequired(l => l.Order)
                .WithMany(o => o.OrderLines)
                .HasForeignKey(l => l.OrderId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<OrderLine>()
                .HasRequired(l => l.Product)
                .WithMany()
                .HasForeignKey(l => l.ProductId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<StockMovement>()
                .HasRequired(m => m.Product)
                .WithMany()
                .HasForeignKey(m => m.ProductId)
                .WillCascadeOnDelete(false);

            base.OnModelCreating(modelBuilder);
        }
    }
}