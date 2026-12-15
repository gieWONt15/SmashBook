namespace SmashBook.Web.Services;

/// <summary>Termin wraz z informacją o zajętych miejscach.</summary>
public sealed record SlotAvailability(int Id, DateTime Start, DateTime End, int Capacity, int Taken)
{
    public int Free => Math.Max(0, Capacity - Taken);

    public bool IsAvailable => Free > 0;
}
