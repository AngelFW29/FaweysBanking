using FaweysBankingApp.Core.Application.Dtos.Dashboard;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IReportService
    {
        Task<AdminDashboardDto> GetAdminDashboardAsync(
            CancellationToken cancellationToken = default);
    }
}
