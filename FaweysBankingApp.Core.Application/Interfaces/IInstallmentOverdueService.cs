namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IInstallmentOverdueService
    {
        Task<int> MarkOverdueInstallmentsAsync(
            CancellationToken cancellationToken = default);
    }
}
