namespace SmashBook.Web.Models;

/// <summary>
/// Cykl życia rezerwacji. Wartość jest zapisywana w bazie jako tekst.
/// </summary>
public enum ReservationStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3
}

public static class ReservationStatusExtensions
{
    /// <summary>Rezerwacja aktywna blokuje miejsce w terminie.</summary>
    public static bool IsActive(this ReservationStatus status) =>
        status is ReservationStatus.Pending or ReservationStatus.Approved;

    public static string ToDisplayName(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "Oczekuje",
        ReservationStatus.Approved => "Zatwierdzona",
        ReservationStatus.Rejected => "Odrzucona",
        ReservationStatus.Cancelled => "Anulowana",
        _ => status.ToString()
    };

    public static string ToCssModifier(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "pending",
        ReservationStatus.Approved => "approved",
        ReservationStatus.Rejected => "rejected",
        ReservationStatus.Cancelled => "cancelled",
        _ => "unknown"
    };

    public static string ToIcon(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "bi-hourglass-split",
        ReservationStatus.Approved => "bi-check-circle-fill",
        ReservationStatus.Rejected => "bi-x-circle-fill",
        ReservationStatus.Cancelled => "bi-slash-circle",
        _ => "bi-question-circle"
    };
}
