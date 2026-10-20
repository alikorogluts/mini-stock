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