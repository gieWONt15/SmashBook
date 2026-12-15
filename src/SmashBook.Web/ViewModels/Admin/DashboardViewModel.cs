namespace SmashBook.Web.ViewModels.Admin;

public sealed class DashboardViewModel
{
    public int ActiveReservations { get; init; }
    public int PendingReservations { get; init; }
    public int TodayReservations { get; init; }
    public int CustomersCount { get; init; }
    public decimal RevenueThisMonth { get; init; }

    /// <summary>Obłożenie terminów w najbliższych 7 dniach (0–1).</summary>
    public double UtilizationNext7Days { get; init; }
    public int FreePlacesNext7Days { get; init; }

    public DashboardChartData Charts { get; init; } = new();
    public IReadOnlyList<AdminReservationRow> LatestPending { get; init; } = [];
    public IReadOnlyList<AdminReservationRow> TodaySchedule { get; init; } = [];
}

/// <summary>Dane wykresów (Chart.js) serializowane do JSON w widoku.</summary>
public sealed class DashboardChartData
{
    public List<string> DayLabels { get; init; } = [];
    public List<int> ApprovedPerDay { get; init; } = [];
    public List<int> PendingPerDay { get; init; } = [];
    public int TodayIndex { get; init; }
    public List<string> ServiceLabels { get; init; } = [];
    public List<int> ReservationsPerService { get; init; } = [];
}
