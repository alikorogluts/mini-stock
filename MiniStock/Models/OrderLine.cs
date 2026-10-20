using System.ComponentModel.DataAnnotations;

namespace MiniStock.Models
{
    public class OrderLine
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int ProductId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Adet en az 1 olmalıdır.")]
        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public virtual Order Order { get; set; }

        public virtual Product Product { get; set; }
    }
}