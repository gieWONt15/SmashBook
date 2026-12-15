using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;

namespace SmashBook.Web.ViewModels;

/// <summary>Wspólne pola formularza rezerwacji (tworzenie i edycja).</summary>
public class ReservationFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz usługę.")]
    [Display(Name = "Usługa")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Wybierz godzinę z listy wolnych terminów.")]
    [Display(Name = "Godzina")]
    public int TimeSlotId { get; set; }

    [StringLength(500, ErrorMessage = "Uwagi mogą mieć maksymalnie {1} znaków.")]
    [Display(Name = "Uwagi dla recepcji (opcjonalnie)")]
    public string? Notes { get; set; }

    /// <summary>Dzień zaznaczony w kalendarzu po otwarciu formularza (np. po kliknięciu godziny na stronie usługi).</summary>
    [BindNever]
    [ValidateNever]
    public DateOnly? InitialDate { get; set; }

    /// <summary>Lista usług do wyboru – wypełniana przez kontroler, nie z formularza.</summary>
    [BindNever]
    [ValidateNever]
    public IReadOnlyList<ServiceCardViewModel> Services { get; set; } = [];
}

public sealed class ReservationCreateViewModel : ReservationFormViewModel
{
    [MustBeTrue(ErrorMessage = "Zaakceptuj zasady rezerwacji.")]
    [Display(Name = "Akceptuję zasady rezerwacji")]
    public bool AcceptTerms { get; set; }
}

public sealed class ReservationEditViewModel : ReservationFormViewModel
{
    public int Id { get; set; }

    /// <summary>Termin aktualnie przypisany do rezerwacji (pozostaje do wyboru, nawet gdy jest pełny).</summary>
    [BindNever]
    [ValidateNever]
    public int CurrentTimeSlotId { get; set; }

    [BindNever]
    [ValidateNever]
    public DateTime CurrentStart { get; set; }

    [BindNever]
    [ValidateNever]
    public DateTime CurrentEnd { get; set; }

    [BindNever]
    [ValidateNever]
    public ReservationStatus Status { get; set; }
}

public sealed record ReservationListItem(
    int Id,
    int ServiceId,
    string ServiceName,
    string CategoryIcon,
    DateTime Start,
    DateTime End,
    ReservationStatus Status,
    decimal TotalPrice,
    string? Notes,
    string? AdminComment,
    bool CanModify);

public sealed class MyReservationsViewModel
{
    public IReadOnlyList<ReservationListItem> Upcoming { get; init; } = [];
    public IReadOnlyList<ReservationListItem> History { get; init; } = [];
}
