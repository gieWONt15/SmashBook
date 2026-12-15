namespace SmashBook.Web.Models;

/// <summary>
/// Termin udostępniony przez administratora do rezerwacji.
/// </summary>
public class TimeSlot
{
    public int Id { get; set; }

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    /// <summary>Liczba rezerwacji, które można przyjąć na ten termin.</summary>
    public int Capacity { get; set; } = 1;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
