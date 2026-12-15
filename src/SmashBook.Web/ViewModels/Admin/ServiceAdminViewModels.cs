using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SmashBook.Web.ViewModels.Admin;

public sealed record AdminServiceRow(
    int Id,
    string Name,
    string CategoryName,
    string CategoryIcon,
    decimal Price,
    int DurationMinutes,
    int MaxParticipants,
    bool IsActive,
    int UpcomingSlots,
    int ActiveReservations,
    int TotalReservations);

public sealed class ServiceFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Podaj nazwę usługi.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Nazwa musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Nazwa")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Dodaj opis usługi.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Opis musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Opis")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj cenę.")]
    [Range(1.0, 10000.0, ErrorMessage = "Cena musi mieścić się w przedziale od {1} do {2} zł.")]
    [Display(Name = "Cena (zł)")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Podaj czas trwania.")]
    [Range(15, 480, ErrorMessage = "Czas trwania musi wynosić od {1} do {2} minut.")]
    [Display(Name = "Czas trwania (min)")]
    public int DurationMinutes { get; set; } = 60;

    [Required(ErrorMessage = "Podaj liczbę miejsc.")]
    [Range(1, 50, ErrorMessage = "Liczba miejsc musi wynosić od {1} do {2}.")]
    [Display(Name = "Miejsca w terminie")]
    public int MaxParticipants { get; set; } = 1;

    [Display(Name = "Usługa aktywna – widoczna dla klientów")]
    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Wybierz kategorię.")]
    [Display(Name = "Kategoria")]
    public int CategoryId { get; set; }

    [BindNever]
    [ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = [];

    public bool IsNew => Id is null;
}

public sealed class ServiceDeleteViewModel
{
    public required AdminServiceRow Service { get; init; }
    public bool CanDelete => Service.TotalReservations == 0;
}
