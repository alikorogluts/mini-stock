using System.ComponentModel.DataAnnotations;

namespace MiniStock.Models
{
    public sealed class PriceRangeAttribute : ValidationAttribute
    {
        public PriceRangeAttribute()
        {
            ErrorMessage =
                "Fiyat en az 0,01 ve en fazla 9999999999999999,99 olmalı ve en fazla iki ondalık basamak içermelidir.";
        }

        public override bool IsValid(object value)
        {
            if (!(value is decimal))
                return false;

            var price = (decimal)value;

            return price >= 0.01m
                && price <= 9999999999999999.99m && decimal.Round(price, 2) == price;
        }
    }
}
