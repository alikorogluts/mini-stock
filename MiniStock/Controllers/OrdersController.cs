using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using MiniStock.Data;
using MiniStock.Services;
using MiniStock.ViewModels;

namespace MiniStock.Controllers
{
    public class OrdersController : Controller
    {
        private readonly StockDbContext db = new StockDbContext();
        public ActionResult Index()
        {
            var orders = db.Orders.AsNoTracking().OrderByDescending(o => o.Id)
                .Select(o => new OrderListItemViewModel {
                    Id = o.Id, CustomerName = o.CustomerName, CreatedAt = o.CreatedAt,
                    Total = o.Total, LineCount = o.OrderLines.Count()
                }).ToList();
            return View(orders);
        }
        public ActionResult Create()
        {
            return View(db.Products.AsNoTracking().OrderBy(p => p.Name).ThenBy(p => p.Id).ToList());
        }
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(OrderFormViewModel model)
        {
            if (!ModelState.IsValid)
                return Json(new { success = false, message = "Müşteri adı, ürün ve adet alanlarını kontrol ediniz." });
            try
            {
                var id = new OrderService(db).Create(model);
                TempData["Success"] = "Sipariş #" + id + " başarıyla kaydedildi.";
                return Json(new { success = true, id, redirectUrl = Url.Action("Index") });
            }
            catch (OrderValidationException ex)
            {
                // Yalnızca iş kuralı mesajları dışarı çıkar; EF/SQL hataları aşağıda genellenir.
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception)
            {
                Response.StatusCode = 500;
                return Json(new { success = false, message = "Sipariş kaydedilemedi. Lütfen tekrar deneyiniz." });
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}


