using SmashBook.Web.Models;
using SmashBook.Web.Services;

namespace SmashBook.Web.ViewModels;

public sealed record ServiceCardViewModel(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int DurationMinutes,
    int MaxParticipants,
    int CategoryId,
    string CategoryName,
    string CategoryIcon,
    DateTime? NextFreeSlot);

public sealed class ServiceCatalogViewModel
{
    public IReadOnlyList<ServiceCategory> Categories { get; init; } = [];
    public IReadOnlyList<ServiceCardViewModel> Services { get; init; } = [];
    public int? CategoryId { get; init; }
    public string? Query { get; init; }
}

public sealed record DayAvailability(DateOnly Date, IReadOnlyList<SlotAvailability> Slots);

public sealed class ServiceDetailsViewModel
{
    public required ServiceCardViewModel Service { get; init; }
    public string? CategoryDescription { get; init; }
    public IReadOnlyList<DayAvailability> Days { get; init; } = [];
}

public sealed class HomeViewModel
{
    public IReadOnlyList<ServiceCardViewModel> Featured { get; init; } = [];
    public int FreeSlotsToday { get; init; }
    public DateTime? NextFreeCourt { get; init; }
}
