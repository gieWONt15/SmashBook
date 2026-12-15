using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SmashBook.Web.Infrastructure;

/// <summary>
/// Pole wyboru (checkbox), które musi być zaznaczone – np. akceptacja regulaminu.
/// Po stronie klienta mapowane na regułę <c>required</c> jQuery Validation.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class MustBeTrueAttribute : ValidationAttribute, IClientModelValidator
{
    public MustBeTrueAttribute() : base("To pole musi zostać zaznaczone.")
    {
    }

    public override bool IsValid(object? value) => value is true;

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-mustbetrue", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}

/// <summary>
/// Data nie może być wcześniejsza niż dzisiejsza. Walidacja działa na serwerze
/// i w przeglądarce (adapter <c>notinpast</c> w site.js).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotInPastAttribute : ValidationAttribute, IClientModelValidator
{
    public NotInPastAttribute() : base("Data nie może być wcześniejsza niż dzisiejsza.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        DateOnly? date = value switch
        {
            DateOnly d => d,
            DateTime dt => DateOnly.FromDateTime(dt),
            _ => null
        };

        if (date is null)
        {
            return ValidationResult.Success;
        }

        var clock = validationContext.GetService(typeof(TimeProvider)) as TimeProvider ?? TimeProvider.System;
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        if (date.Value >= today)
        {
            return ValidationResult.Success;
        }

        var members = validationContext.MemberName is { } name ? new[] { name } : null;
        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), members);
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-notinpast", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
