namespace SmashBook.Web.Services;

/// <summary>
/// Reguły biznesowe rezerwacji: dostępność terminów, tworzenie, edycja,
/// anulowanie oraz zatwierdzanie/odrzucanie przez administratora.
/// </summary>
public interface IReservationService
{
    Task<IReadOnlyList<SlotAvailability>> GetSlotsAsync(int serviceId, DateOnly date, CancellationToken ct = default);

    Task<IReadOnlyList<DateOnly>> GetAvailableDatesAsync(int serviceId, DateOnly from, DateOnly to, CancellationToken ct = default);

    Task<OperationResult> CreateAsync(string userId, int timeSlotId, string? notes, CancellationToken ct = default);

    Task<OperationResult> UpdateAsync(string userId, int reservationId, int timeSlotId, string? notes, CancellationToken ct = default);

    Task<OperationResult> CancelAsync(string userId, int reservationId, CancellationToken ct = default);

    Task<OperationResult> ApproveAsync(int reservationId, string? comment, CancellationToken ct = default);

    Task<OperationResult> RejectAsync(int reservationId, string? comment, CancellationToken ct = default);
}
