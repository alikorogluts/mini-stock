using System;
using System.Data;
using System.Linq;
using MiniStock.Data;
using MiniStock.Models;
using MiniStock.ViewModels;

namespace MiniStock.Services
{
    // Aynı context ve transaction: bir satır başarısızsa tüm işlem geri alınır.
    public class OrderValidationException : Exception { public OrderValidationException(string message) : base(message) { } }
    public class OrderService
    {
        private readonly StockDbContext db;
        public OrderService(StockDbContext db) { this.db = db; }

        public int Create(OrderFormViewModel form)
        {
            if (form == null || string.IsNullOrWhiteSpace(form.CustomerName) || form.CustomerName.Trim().Length > 100)
                throw new OrderValidationException("Müşteri adı zorunludur ve en fazla 100 karakter olabilir.");
            if (form.Lines == null || form.Lines.Count == 0 || form.Lines.Count > 100 ||
                form.Lines.Any(l => l == null || l.ProductId <= 0 || l.Quantity <= 0))
                throw new OrderValidationException("1–100 geçerli ürün/adet satırı giriniz.");
            if (form.Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1))
                throw new OrderValidationException("Aynı ürünü tek satırda giriniz.");

            using (var transaction = db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                var order = new Order { CustomerName = form.CustomerName.Trim(), CreatedAt = DateTime.UtcNow };
                // Her istekte aynı kilit sırası, ters sıralı siparişlerde deadlock riskini azaltır.
                foreach (var item in form.Lines.OrderBy(l => l.ProductId))
                {
                    var product = db.Products.SqlQuery(
                        "SELECT * FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Id = @p0", item.ProductId).SingleOrDefault();
                    if (product == null) throw new OrderValidationException("Seçilen ürün artık mevcut değil.");
                    if (product.Stock < item.Quantity)
                        throw new OrderValidationException(product.Name + " için stok yetersiz.");
                    var lineTotal = product.Price * item.Quantity;
                    if (lineTotal > 9999999999999999.99m - order.Total)
                        throw new OrderValidationException("Sipariş toplamı izin verilen tutarı aşıyor.");
                    order.Total += lineTotal;
                    order.OrderLines.Add(new OrderLine { ProductId = product.Id, Quantity = item.Quantity, UnitPrice = product.Price });
                    product.Stock -= item.Quantity;

                }
                db.Orders.Add(order);
                db.SaveChanges();
                foreach (var line in order.OrderLines)
                    db.StockMovements.Add(new StockMovement {
                        ProductId = line.ProductId, Change = -line.Quantity,
                        Reason = "Sipariş #" + order.Id, CreatedAt = order.CreatedAt
                    });
                db.SaveChanges();
                transaction.Commit();
                return order.Id;
            }
        }
    }
}


