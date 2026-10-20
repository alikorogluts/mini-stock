using MiniStock.Data;
using MiniStock.Models;
using System.Data.Entity.Migrations;
using System.Linq;

namespace MiniStock.Migrations
{
    internal sealed class Configuration
        : DbMigrationsConfiguration<StockDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
        }

        protected override void Seed(StockDbContext context)
        {
            // Mevcut ürünlerin stoklarını tekrar başlangıca döndürme.
            if (!context.Products.Any())
            {
                context.Products.AddRange(new[]
                {
                    new Product
                    {
                        Name = "Kalem", Sku = "KLM-001",
                        Price = 10m, Stock = 100
                    },
                    new Product
                    {
                        Name = "Defter", Sku = "DFT-001",
                        Price = 40m, Stock = 50
                    },
                    new Product
                    {
                        Name = "Silgi", Sku = "SLG-001",
                        Price = 5m, Stock = 3
                    },
                    new Product
                    {
                        Name = "Cetvel", Sku = "CTV-001",
                        Price = 15m, Stock = 1
                    },
                    new Product
                    {
                        Name = "Çanta", Sku = "CNT-001",
                        Price = 350m, Stock = 0
                    }
                });

                context.SaveChanges();
            }
        }
    }
}