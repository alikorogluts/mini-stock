using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MiniStock.Models
{
    public class Order
    {
        public Order()
        {
            OrderLines = new List<OrderLine>();
        }

        public int Id { get; set; }

        [Required(ErrorMessage = "Müşteri adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Müşteri adı")]
        public string CustomerName { get; set; }

        public DateTime CreatedAt { get; set; }

        public decimal Total { get; set; }

        public virtual ICollection<OrderLine> OrderLines { get; set; }
    }
}