using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure.Interception;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;
using MiniStock.Data;
using MiniStock.Models;
using MiniStock.Services;
using MiniStock.ViewModels;
using MiniStock.Infrastructure;

class FailMovementInsert : DbCommandInterceptor
{
    public override void ReaderExecuting(DbCommand command, DbCommandInterceptionContext<DbDataReader> context) {
        if (command.CommandText.Contains("INSERT [dbo].[StockMovements]")) throw new InvalidOperationException("Controlled movement insert failure");
    }
    public override void NonQueryExecuting(DbCommand command, DbCommandInterceptionContext<int> context) {
        if (command.CommandText.Contains("INSERT [dbo].[StockMovements]")) throw new InvalidOperationException("Controlled movement insert failure");
    }
}
class IntegrationTests
{
    static string prefix = "TEST-" + Guid.NewGuid().ToString("N").Substring(0, 12);
    static List<int> ids = new List<int>();
    static int assertions;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); assertions++; Console.WriteLine("PASS " + name); }
    static OrderFormViewModel Form(params int[] pairs) {
        var f = new OrderFormViewModel { CustomerName = prefix, Lines = new List<OrderItemViewModel>() };
        for (int i = 0; i < pairs.Length; i += 2) f.Lines.Add(new OrderItemViewModel { ProductId = pairs[i], Quantity = pairs[i+1] });
        return f;
    }
    static int Create(OrderFormViewModel f) { using (var db = new StockDbContext()) return new OrderService(db).Create(f); }
    static void Rejected(OrderFormViewModel f, string name) {
        try { Create(f); throw new Exception("Expected rejection: " + name); }
        catch (OrderValidationException) { Check(true, name); }
    }
    static int Stock(int id) { using (var db = new StockDbContext()) return db.Products.Find(id).Stock; }
    static void Binder(string input, bool valid, decimal expected) {
        var context = new ModelBindingContext { ModelName = "Price", ModelMetadata = ModelMetadataProviders.Current.GetMetadataForType(null, typeof(decimal)),
            ValueProvider = new NameValueCollectionValueProvider(new System.Collections.Specialized.NameValueCollection { { "Price", input } }, CultureInfo.GetCultureInfo("tr-TR")) };
        var value = new TurkishDecimalBinder().BindModel(new ControllerContext(), context);
        Check(context.ModelState.IsValid == valid && (!valid || (decimal)value == expected), "decimal " + input);
    }
    static int Main() {
        Database.SetInitializer<StockDbContext>(null);
        try {
            Binder("12,50", true, 12.50m); Binder("12.50", false, 0); Binder("abc", false, 0);
            var range = new PriceRangeAttribute();
            Check(!range.IsValid(0m) && !range.IsValid(-1m) && !range.IsValid(0.001m) && range.IsValid(0.01m), "price boundaries");
            using (var db = new StockDbContext()) {
                foreach (var pair in new[] { new { Name="Kalem", Stock=100, Price=10m }, new { Name="Defter", Stock=50, Price=40m }, new { Name="Silgi", Stock=3, Price=5m }, new { Name="Cetvel", Stock=1, Price=15m } }) {
                    var p = new Product { Name=prefix+pair.Name, Sku=prefix+pair.Name, Stock=pair.Stock, Price=pair.Price };
                    db.Products.Add(p); db.SaveChanges(); ids.Add(p.Id);
                }
            }
            int penId = ids[0], rulerId = ids[3];
            int order = Create(Form(ids[0], 2, ids[1], 5));
            Check(Stock(ids[0]) == 98 && Stock(ids[1]) == 45, "A stocks 98 / 45");
            using (var db = new StockDbContext()) {
                Check(db.Orders.Find(order).Total == 220m, "A server total");
                Check(db.OrderLines.Count(l => l.OrderId == order) == 2, "A two lines");
                Check(db.StockMovements.Count(m => ids.Contains(m.ProductId)) == 2, "A two movements");
                Check(db.StockMovements.Where(m => ids.Contains(m.ProductId)).All(m => m.Reason == "Sipariş #" + order), "movement order number");
            }
            Rejected(Form(ids[0], 2, ids[2], 5), "B insufficient stock rejected");
            Check(Stock(ids[0]) == 98 && Stock(ids[2]) == 3, "B stocks unchanged");
            using (var db = new StockDbContext()) {
                Check(db.Orders.Count(o => o.CustomerName == prefix) == 1 && db.OrderLines.Count(l => ids.Contains(l.ProductId)) == 2 && db.StockMovements.Count(m => ids.Contains(m.ProductId)) == 2, "B all three table counts unchanged");
            }
            var interceptor = new FailMovementInsert();
            bool forcedFailure = false;
            DbInterception.Add(interceptor);
            try { Create(Form(ids[0], 1)); }
            catch (Exception ex) {
                while (ex.InnerException != null) ex = ex.InnerException;
                if (ex.Message != "Controlled movement insert failure") throw;
                forcedFailure = true;
            }
            finally { DbInterception.Remove(interceptor); }
            Check(forcedFailure && Stock(ids[0]) == 98, "failure in second SaveChanges rolls back stock");
            using (var db = new StockDbContext()) {
                Check(db.Orders.Count(o => o.CustomerName == prefix) == 1 && db.OrderLines.Count(l => ids.Contains(l.ProductId)) == 2 && db.StockMovements.Count(m => ids.Contains(m.ProductId)) == 2, "failure in second SaveChanges rolls back all tables");
            }
            Rejected(Form(ids[0], 1, ids[0], 2), "duplicate lines");
            Rejected(Form(ids[0], 0), "zero quantity");
            Rejected(Form(int.MaxValue, 1), "missing product");
            var gate = new ManualResetEventSlim(false);
            int success = 0, refused = 0;
            var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run(() => {
                gate.Wait(); try { Create(Form(ids[3], 1)); Interlocked.Increment(ref success); }
                catch (OrderValidationException) { Interlocked.Increment(ref refused); }
            })).ToArray();
            gate.Set(); Task.WaitAll(tasks);
            Check(success == 1 && refused == 1 && Stock(ids[3]) == 0, "last item concurrent orders: one success");
            using (var db = new StockDbContext()) {
                Check(db.StockMovements.Count(m => m.ProductId == rulerId) == 1, "concurrent one movement");
                db.Database.ExecuteSqlCommand("UPDATE dbo.Products SET Price = 20 WHERE Id = @p0", ids[0]);
                Check(db.OrderLines.Single(l => l.OrderId == order && l.ProductId == penId).UnitPrice == 10m, "historical unit price preserved");
                int updated = db.Database.ExecuteSqlCommand("UPDATE dbo.Products SET Stock=100 WHERE Id=@p0 AND Stock=100", ids[0]);
                Check(updated == 0 && Stock(ids[0]) == 98, "stale product edit cannot overwrite order stock");
                var constraints = db.Database.SqlQuery<string>("SELECT name FROM sys.check_constraints WHERE parent_object_id IN (OBJECT_ID('dbo.Products'),OBJECT_ID('dbo.OrderLines'))").ToList();
                Check(constraints.Contains("CK_Products_Stock") && constraints.Contains("CK_Products_Price") && constraints.Contains("CK_OrderLines_Quantity"), "database check constraints exist");
            }
            Console.WriteLine("SUCCESS: " + assertions + " assertions"); return 0;
        }
        catch (Exception ex) { Console.WriteLine("FAIL: " + ex.GetType().Name + (ex.GetType() == typeof(Exception) ? " " + ex.Message : " (details suppressed)")); return 1; }
        finally {
            using (var db = new StockDbContext()) {
                using (var tx = db.Database.BeginTransaction()) {
                    // Delete only this run's exact product IDs and unique customer marker.
                    foreach (int id in ids) {
                        db.Database.ExecuteSqlCommand("DELETE dbo.StockMovements WHERE ProductId=@p0", id);
                        db.Database.ExecuteSqlCommand("DELETE dbo.OrderLines WHERE ProductId=@p0", id);
                        db.Database.ExecuteSqlCommand("DELETE dbo.Products WHERE Id=@p0", id);
                    }
                    db.Database.ExecuteSqlCommand("DELETE dbo.Orders WHERE CustomerName=@p0", prefix);
                    tx.Commit();
                }
            }
            Console.WriteLine("Controlled test data cleaned.");
        }
    }
}


