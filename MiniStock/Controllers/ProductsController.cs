using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MiniStock.Data;
using MiniStock.ViewModels;

namespace MiniStock.Controllers
{
    public class ProductsController : Controller
    {
        private readonly StockDbContext db = new StockDbContext();

        public ActionResult Index(string search, int page = 1)
        {
            const int pageSize = 10;

            search = (search ?? "").Trim();

            IQueryable<MiniStock.Models.Product> query =
            db.Products.AsNoTracking();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.Contains(search));
            }

            var totalCount = query.Count();

            var totalPages = Math.Max(1,
                (int)Math.Ceiling((double)totalCount / pageSize));

            page = Math.Min(Math.Max(page, 1), totalPages);

            var model = new ProductListViewModel
            {
                Search = search,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Products = query
                    .OrderBy(p => p.Name)
                    .ThenBy(p => p.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList()
            };

            return View(model);
        }

        public ActionResult Create() { return View("Form", new ProductFormViewModel()); }

        public ActionResult Edit(int id)
        {
            var p = db.Products.AsNoTracking().SingleOrDefault(x => x.Id == id);
            if (p == null) return HttpNotFound();
            return View("Form", new ProductFormViewModel {
                Name = p.Name, Sku = p.Sku, Price = p.Price, Stock = p.Stock, OriginalStock = p.Stock
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(ProductFormViewModel model) { return Save(model, null); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(int id, ProductFormViewModel model) { return Save(model, id); }

        private ActionResult Save(ProductFormViewModel model, int? id)
        {
            model.Name = (model.Name ?? "").Trim();
            model.Sku = (model.Sku ?? "").Trim();
            if (db.Products.Any(p => p.Sku == model.Sku && (!id.HasValue || p.Id != id.Value)))
                ModelState.AddModelError("Sku", "Bu SKU zaten kullanılıyor.");
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                if (id.HasValue)
                {
                    // Sipariş sırasında değişen stoğu eski form değeriyle ezme.
                    int changed = db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Products SET Name=@p0, Sku=@p1, Price=@p2, Stock=@p3 WHERE Id=@p4 AND Stock=@p5",
                        model.Name, model.Sku, model.Price, model.Stock, id.Value, model.OriginalStock);
                    if (changed == 0)
                    {
                        ModelState.AddModelError("", "Ürün silinmiş veya stok değişmiş. Sayfayı yenileyip tekrar deneyiniz.");
                        return View("Form", model);
                    }
                }
                else
                {
                    db.Products.Add(new MiniStock.Models.Product {
                        Name = model.Name, Sku = model.Sku, Price = model.Price, Stock = model.Stock
                    });
                    db.SaveChanges();
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                var error = ex;
                while (error.InnerException != null) error = error.InnerException;
                var sql = error as System.Data.SqlClient.SqlException;
                if (sql != null && (sql.Number == 2601 || sql.Number == 2627))
                    ModelState.AddModelError("Sku", "Bu SKU başka bir işlem tarafından kaydedildi. Farklı bir SKU giriniz.");
                else ModelState.AddModelError("", "Ürün kaydedilemedi. Lütfen tekrar deneyiniz.");
                return View("Form", model);
            }
        }

        public ActionResult History(int id)
        {
            var product = db.Products.AsNoTracking().SingleOrDefault(p => p.Id == id);
            if (product == null) return HttpNotFound();
            ViewBag.ProductName = product.Name;
            return View(db.StockMovements.AsNoTracking().Where(m => m.ProductId == id)
                .OrderByDescending(m => m.Id).ToList());
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
