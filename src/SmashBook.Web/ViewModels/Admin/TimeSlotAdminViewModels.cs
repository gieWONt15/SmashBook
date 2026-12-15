using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SmashBook.Web.Infrastructure;

namespace SmashBook.Web.ViewModels.Admin;

public sealed record ServiceOption(int Id, string Name, int DurationMinutes, int MaxParticipants, bool IsActive);

/// <summary>Model listy wyboru usługi w formularzach terminów.</summary>
public sealed record ServiceSelectModel(IReadOnlyList<ServiceOption> Services, int SelectedId);

public sealed record TimeSlotRow(
    int Id,
    int ServiceId,
    string ServiceName,
    DateTime Start,
    DateTime End,
    int Capacity,
    int Taken,
    int TotalReservations)
{
    public int Free => Math.Max(0, Capacity - Taken);
}

public sealed class TimeSlotIndexViewModel
{
    public int? ServiceId { get; init; }
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public IReadOnlyList<ServiceOption> Services { get; init; } = [];
    public IReadOnlyList<TimeSlotRow> Slots { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public int FilteredCount { get; init; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)PageSize));
}

public sealed class TimeSlotCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz usługę.")]
    [Display(Name = "Usługa")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Podaj datę.")]
    [NotInPast]
    [Display(Name = "Data")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Podaj godzinę rozpoczęcia.")]
    [Display(Name = "Godzina rozpoczęcia")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "Podaj liczbę miejsc.")]
    [Range(1, 50, ErrorMessage = "Liczba miejsc musi wynosić od {1} do {2}.")]
    [Display(Name = "Liczba miejsc")]
    public int Capacity { get; set; } = 1;

    [BindNever]
    [ValidateNever]
    public IReadOnlyList<ServiceOption> Services { get; set; } = [];
}

public sealed class TimeSlotGenerateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz usługę.")]
    [Display(Name = "Usługa")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Podaj datę początkową.")]
    [NotInPast]
    [Display(Name = "Od dnia")]
    public DateOnly? From { get; set; }

    [Required(ErrorMessage = "Podaj datę końcową.")]
    [Display(Name = "Do dnia")]
    public DateOnly? To { get; set; }

    [Required(ErrorMessage = "Podaj godzinę otwarcia.")]
    [Display(Name = "Pierwszy termin od")]
    public TimeOnly? DayStart { get; set; }

    [Required(ErrorMessage = "Podaj godzinę zamknięcia.")]
    [Display(Name = "Ostatni termin kończy się o")]
    public TimeOnly? DayEnd { get; set; }

    [Required(ErrorMessage = "Podaj liczbę miejsc.")]
    [Range(1, 50, ErrorMessage = "Liczba miejsc musi wynosić od {1} do {2}.")]
    [Display(Name = "Liczba miejsc w terminie")]
    public int Capacity { get; set; } = 1;

    [Display(Name = "Dni tygodnia")]
    public List<DayOfWeek> Days { get; set; } = [];

    [BindNever]
    [ValidateNever]
    public IReadOnlyList<ServiceOption> Services { get; set; } = [];
}
