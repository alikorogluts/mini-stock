using System.ComponentModel.DataAnnotations;
using MiniStock.Models;

namespace MiniStock.ViewModels
{
    public class ProductFormViewModel
    {
        public int OriginalStock { get; set; }
        [Required(ErrorMessage = "Ürün adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ürün adı")]
        public string Name { get; set; }

        [Required(ErrorMessage = "SKU zorunludur.")]
        [StringLength(50)]
        [Display(Name = "SKU")]
        public string Sku { get; set; }

        [PriceRange]
        [Display(Name = "Fiyat")]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue,
            ErrorMessage = "Stok negatif olamaz.")]
        [Display(Name = "Stok")]
        public int Stock { get; set; }
    }
}
