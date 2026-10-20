using System;
using System.Collections.Generic;
using MiniStock.Models;

namespace MiniStock.ViewModels
{
    public class ProductListViewModel
    {
        public List<Product> Products { get; set; }
        public string Search { get; set; }
        public int Page { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; } = 10;

        public int TotalPages
        {
            get
            {
                return Math.Max(1,
                    (int)Math.Ceiling((double)TotalCount / PageSize));
            }
        }
    }
}