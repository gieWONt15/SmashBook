namespace SmashBook.Web.Services;

/// <summary>Parametry generatora terminów (seria godzin w wybranych dniach tygodnia).</summary>
public sealed record SlotGenerationRequest(
    int ServiceId,
    DateOnly From,
    DateOnly To,
    IReadOnlyCollection<DayOfWeek> Days,
    TimeOnly DayStart,
    TimeOnly DayEnd,
    int Capacity);

public sealed record SlotGenerationResult(int Created, int SkippedOverlapping, string? Error = null)
{
    public bool Succeeded => Error is null;
}

/// <summary>Zarządzanie terminami przez administratora.</summary>
public interface ITimeSlotService
{
    Task<OperationResult> CreateAsync(int serviceId, DateTime start, int capacity, CancellationToken ct = default);

    Task<SlotGenerationResult> GenerateAsync(SlotGenerationRequest request, CancellationToken ct = default);

    Task<OperationResult> DeleteAsync(int timeSlotId, CancellationToken ct = default);
}
