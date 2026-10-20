using System.Globalization;
using System.Web.Mvc;

namespace MiniStock.Infrastructure
{
    // Binlik ayırıcı kabul edilmez: 12.50 yanlışlıkla 1250 olarak kaydedilmesin.
    public sealed class TurkishDecimalBinder : IModelBinder
    {
        public object BindModel(ControllerContext controllerContext, ModelBindingContext bindingContext)
        {
            var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (value == null) return 0m;
            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);
            decimal result;
            if (decimal.TryParse(value.AttemptedValue,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
                CultureInfo.GetCultureInfo("tr-TR"), out result)) return result;
            bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Geçerli bir tutar giriniz (örnek: 12,50; binlik ayırıcı kullanmayınız).");
            return 0m;
        }
    }
}
