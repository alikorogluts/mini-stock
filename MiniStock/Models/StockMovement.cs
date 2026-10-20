using System;
using System.ComponentModel.DataAnnotations;

namespace MiniStock.Models
{
    public class StockMovement
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public int Change { get; set; }

        [Required]
        [StringLength(200)]
        public string Reason { get; set; }

        public DateTime CreatedAt { get; set; }

        public virtual Product Product { get; set; }
    }
}