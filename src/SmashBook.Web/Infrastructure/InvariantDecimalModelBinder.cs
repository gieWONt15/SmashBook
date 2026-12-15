using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SmashBook.Web.Infrastructure;

/// <summary>
/// Wiąże kwoty niezależnie od separatora dziesiętnego: akceptuje "79,99" (polska kultura)
/// oraz "79.99" (wartość wysyłana przez &lt;input type="number"&gt;).
/// </summary>
public sealed class InvariantDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

        var raw = valueResult.FirstValue?.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            if (!bindingContext.ModelMetadata.IsReferenceOrNullableType)
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName,
                    $"Pole „{bindingContext.ModelMetadata.GetDisplayName()}” jest wymagane.");
            }

            return Task.CompletedTask;
        }

        var normalized = raw.Replace(" ", string.Empty)
            .Replace(" ", string.Empty)
            .Replace(',', '.');

        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            bindingContext.Result = ModelBindingResult.Success(value);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Podaj poprawną kwotę, np. 79,99.");
        }

        return Task.CompletedTask;
    }
}

public sealed class InvariantDecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return type == typeof(decimal) ? new InvariantDecimalModelBinder() : null;
    }
}
