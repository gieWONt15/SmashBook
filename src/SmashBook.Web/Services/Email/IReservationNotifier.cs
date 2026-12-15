namespace SmashBook.Web.Services.Email;

/// <summary>Powiadomienia e-mail o zdarzeniach w cyklu życia rezerwacji.</summary>
public interface IReservationNotifier
{
    Task ReservationCreatedAsync(int reservationId, CancellationToken ct = default);

    Task ReservationRescheduledAsync(int reservationId, CancellationToken ct = default);

    Task ReservationCancelledAsync(int reservationId, CancellationToken ct = default);

    Task ReservationStatusChangedAsync(int reservationId, CancellationToken ct = default);
}
