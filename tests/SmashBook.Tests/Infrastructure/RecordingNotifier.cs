using SmashBook.Web.Services.Email;

namespace SmashBook.Tests.Infrastructure;

/// <summary>Atrapa powiadomień – zapamiętuje zdarzenia zamiast wysyłać e-maile.</summary>
public sealed class RecordingNotifier : IReservationNotifier
{
    public List<(string Event, int ReservationId)> Events { get; } = [];

    public Task ReservationCreatedAsync(int reservationId, CancellationToken ct = default) => Record("created", reservationId);

    public Task ReservationRescheduledAsync(int reservationId, CancellationToken ct = default) => Record("rescheduled", reservationId);

    public Task ReservationCancelledAsync(int reservationId, CancellationToken ct = default) => Record("cancelled", reservationId);

    public Task ReservationStatusChangedAsync(int reservationId, CancellationToken ct = default) => Record("status", reservationId);

    private Task Record(string name, int reservationId)
    {
        Events.Add((name, reservationId));
        return Task.CompletedTask;
    }
}
