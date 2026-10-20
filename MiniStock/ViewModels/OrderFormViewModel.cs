using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MiniStock.ViewModels
{
    public class OrderFormViewModel
    {
        [Required(ErrorMessage = "Müşteri adı zorunludur.")]
        [StringLength(100)]
        public string CustomerName { get; set; }
        public List<OrderItemViewModel> Lines { get; set; }
    }
    public class OrderItemViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Ürün seçiniz.")]
        public int ProductId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Adet en az 1 olmalıdır.")]
        public int Quantity { get; set; }
    }
    public class OrderListItemViewModel
    {
        public int Id { get; set; }
        public string CustomerName { get; set; }
        public DateTime CreatedAt { get; set; }
        public int LineCount { get; set; }
        public decimal Total { get; set; }
    }
}
