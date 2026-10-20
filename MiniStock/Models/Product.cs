using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniStock.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ürün adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ürün adı")]
        public string Name { get; set; }

        [Required(ErrorMessage = "SKU zorunludur.")]
        [StringLength(50)]
        [Index("IX_Product_Sku", IsUnique = true)]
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