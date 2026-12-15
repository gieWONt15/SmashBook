using SmashBook.Web.Models;

namespace SmashBook.Web.ViewModels.Admin;

public sealed record AdminReservationRow(
    int Id,
    string CustomerName,
    string CustomerEmail,
    string ServiceName,
    DateTime Start,
    DateTime End,
    ReservationStatus Status,
    decimal TotalPrice,
    string? Notes,
    string? AdminComment,
    DateTime CreatedAt);

public sealed class AdminReservationIndexViewModel
{
    public ReservationStatus? Status { get; init; }
    public string? Query { get; init; }
    public bool UpcomingOnly { get; init; }
    public IReadOnlyDictionary<ReservationStatus, int> Counts { get; init; } = new Dictionary<ReservationStatus, int>();
    public IReadOnlyList<AdminReservationRow> Items { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public int FilteredCount { get; init; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)PageSize));
    public int CountFor(ReservationStatus status) => Counts.TryGetValue(status, out var count) ? count : 0;
    public int AllCount => Counts.Values.Sum();
}
