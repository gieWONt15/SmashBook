using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync(CancellationToken ct = default);
}
